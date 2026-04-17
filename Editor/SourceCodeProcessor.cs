using System;
using System.Collections.Generic;
using System.Text;

namespace TypeRegistries
{
    internal static class SourceCodeProcessor
    {
        public static List<TextValue> GetRelevantTypes(TypeRegistry typeRegistry, List<TypeDeclaration> typeDeclarations)
        {
            List<TextValue> typeNames = new();
            Type derivedFrom = typeRegistry.DerivedFrom;
            string fullName = derivedFrom.FullName!;
            string shortName = derivedFrom.Name;
            Span<char> shortNameWithDot = stackalloc char[shortName.Length + 1];
            shortName.AsSpan().CopyTo(shortNameWithDot.Slice(1));
            shortNameWithDot[0] = '.';
            foreach (TypeDeclaration typeDeclaration in typeDeclarations)
            {
                foreach (TextValue baseType in typeDeclaration.baseTypes)
                {
                    if (baseType.Equals(fullName) || baseType.Equals(shortName) || baseType.EndsWith(shortNameWithDot))
                    {
                        typeNames.Add(typeDeclaration.fullTypeName);
                        break;
                    }
                }
            }

            return typeNames;
        }

        public static List<TypeDeclaration> GetTypeDeclarations(string sourceCode)
        {
            string cleanedCode = StripCommentsAndStrings(sourceCode);
            return ParseTypeDeclarations(cleanedCode.AsSpan());
        }

        private static string StripCommentsAndStrings(string sourceCode)
        {
            StringBuilder result = new(sourceCode.Length);
            int i = 0;
            while (i < sourceCode.Length)
            {
                char c = sourceCode[i];

                // raw strings
                if (c == '"' && i + 2 < sourceCode.Length && sourceCode[i + 1] == '"' && sourceCode[i + 2] == '"')
                {
                    i += 3;
                    while (i + 2 < sourceCode.Length)
                    {
                        if (sourceCode[i] == '"' && sourceCode[i + 1] == '"' && sourceCode[i + 2] == '"')
                        {
                            i += 3;
                            break;
                        }

                        i++;
                    }

                    result.Append(' ');
                    continue;
                }

                // verbatim string
                if (c == '@' && i + 1 < sourceCode.Length && sourceCode[i + 1] == '"')
                {
                    i += 2;
                    while (i < sourceCode.Length)
                    {
                        if (sourceCode[i] == '"')
                        {
                            if (i + 1 < sourceCode.Length && sourceCode[i + 1] == '"')
                            {
                                i += 2;
                            }
                            else
                            {
                                i++;
                                break;
                            }
                        }
                        else
                        {
                            i++;
                        }
                    }

                    result.Append(' ');
                    continue;
                }

                // strings
                if (c == '"')
                {
                    i++;
                    while (i < sourceCode.Length)
                    {
                        if (sourceCode[i] == '\\' && i + 1 < sourceCode.Length)
                        {
                            i += 2;
                        }
                        else if (sourceCode[i] == '"')
                        {
                            i++;
                            break;
                        }
                        else if (sourceCode[i] == '\n')
                        {
                            // unterminated string, bail
                            break;
                        }
                        else
                        {
                            i++;
                        }
                    }

                    result.Append(' ');
                    continue;
                }

                // character literals
                if (c == '\'')
                {
                    i++;
                    while (i < sourceCode.Length)
                    {
                        if (sourceCode[i] == '\\' && i + 1 < sourceCode.Length)
                        {
                            i += 2;
                        }
                        else if (sourceCode[i] == '\'')
                        {
                            i++;
                            break;
                        }
                        else if (sourceCode[i] == '\n')
                        {
                            break;
                        }
                        else
                        {
                            i++;
                        }
                    }

                    result.Append(' ');
                    continue;
                }

                // single-line comments
                if (c == '/' && i + 1 < sourceCode.Length && sourceCode[i + 1] == '/')
                {
                    while (i < sourceCode.Length && sourceCode[i] != '\n')
                    {
                        i++;
                    }

                    continue;
                }

                // multi-line comments
                if (c == '/' && i + 1 < sourceCode.Length && sourceCode[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < sourceCode.Length)
                    {
                        if (sourceCode[i] == '*' && sourceCode[i + 1] == '/')
                        {
                            i += 2;
                            break;
                        }

                        i++;
                    }

                    result.Append(' ');
                    continue;
                }

                result.Append(c);
                i++;
            }

            return result.ToString();
        }

        private static List<TypeDeclaration> ParseTypeDeclarations(ReadOnlySpan<char> sourceCode)
        {
            List<TypeDeclaration> declarations = new();
            List<Token> tokens = ReadTokens(sourceCode);
            Stack<NamespaceInfo> namespaceStack = new();
            Stack<string> nestedTypeStack = new();
            int index = 0;
            int scopeDepth = 0;
            while (TryReadNextToken(out Token token))
            {
                if (token.type == TokenType.StartScope)
                {
                    scopeDepth++;
                    continue;
                }
                else if (token.type == TokenType.EndScope)
                {
                    scopeDepth--;
                    while (nestedTypeStack.Count > 0 && GetNestedTypeDepth() > scopeDepth)
                    {
                        nestedTypeStack.Pop();
                    }

                    while (namespaceStack.Count > 0 && namespaceStack.Peek().scopeDepth > scopeDepth && namespaceStack.Peek().scopeDepth != -1) // -1 = file-scoped
                    {
                        namespaceStack.Pop();
                    }

                    continue;
                }

                if (token.type == TokenType.Content)
                {
                    ReadOnlySpan<char> contentSpan = sourceCode.Slice(token.start, token.length);
                    if (contentSpan.SequenceEqual("namespace".AsSpan()))
                    {
                        if (TryReadNextToken(out Token namespaceToken) && namespaceToken.type == TokenType.Content)
                        {
                            ReadOnlySpan<char> namespaceName = sourceCode.Slice(namespaceToken.start, namespaceToken.length);
                            if (TryPeekNextToken(out Token next))
                            {
                                if (next.type == TokenType.Semicolon)
                                {
                                    // file-scoped namespace
                                    TryReadNextToken(out _); // consume semicolon
                                    namespaceStack.Push(new NamespaceInfo(namespaceName, -1)); // -1 = file scope
                                }
                                else if (next.type == TokenType.StartScope)
                                {
                                    TryReadNextToken(out _); // consume {
                                    namespaceStack.Push(new NamespaceInfo(namespaceName, scopeDepth + 1));
                                    scopeDepth++;
                                }
                            }
                        }

                        continue;
                    }

                    // check for type declaration
                    if (IsTypeDeclaration(contentSpan))
                    {
                        if (!TryReadNextToken(out Token typeNameToken) || typeNameToken.type != TokenType.Content)
                        {
                            continue;
                        }

                        ReadOnlySpan<char> typeName = sourceCode.Slice(typeNameToken.start, typeNameToken.length);
                        string fullTypeName = BuildFullTypeName(namespaceStack, nestedTypeStack, typeName);
                        if (TryPeekNextToken(out Token peek) && peek.type == TokenType.GenericStart)
                        {
                            SkipGenericParameters();
                        }

                        List<TextValue> baseTypes = new();
                        if (TryPeekNextToken(out Token nextToken))
                        {
                            if (nextToken.type == TokenType.Colon)
                            {
                                TryReadNextToken(out _); // consume colon
                                while (TryReadNextToken(out Token baseToken))
                                {
                                    if (baseToken.type == TokenType.Content)
                                    {
                                        ReadOnlySpan<char> baseType = sourceCode.Slice(baseToken.start, baseToken.length);
                                        if (baseType.SequenceEqual("where".AsSpan()))
                                        {
                                            while (TryPeekNextToken(out Token whereToken) && whereToken.type != TokenType.StartScope)
                                            {
                                                TryReadNextToken(out _);
                                            }

                                            break;
                                        }

                                        baseTypes.Add(new(baseType));
                                        if (TryPeekNextToken(out Token genericPeek) && genericPeek.type == TokenType.GenericStart)
                                        {
                                            SkipGenericParameters();
                                        }

                                        if (!TryPeekNextToken(out Token commaPeek) || commaPeek.type != TokenType.Comma)
                                        {
                                            break;
                                        }

                                        TryReadNextToken(out _); // consume comma
                                    }
                                    else
                                    {
                                        break;
                                    }
                                }
                            }
                        }

                        declarations.Add(new TypeDeclaration(typeName, fullTypeName, baseTypes));
                        if (TryPeekNextToken(out Token braceCheck) && braceCheck.type == TokenType.StartScope)
                        {
                            nestedTypeStack.Push(fullTypeName + "|" + (scopeDepth + 1));
                        }
                    }
                }
            }

            return declarations;

            int GetNestedTypeDepth()
            {
                if (nestedTypeStack.Count == 0) return -1;
                string top = nestedTypeStack.Peek();
                int pipeIndex = top.LastIndexOf('|');
                return int.Parse(top.Substring(pipeIndex + 1));
            }

            bool TryReadNextToken(out Token nextToken)
            {
                if (index < tokens.Count)
                {
                    nextToken = tokens[index++];
                    return true;
                }

                nextToken = default;
                return false;
            }

            bool TryPeekNextToken(out Token nextToken)
            {
                if (index < tokens.Count)
                {
                    nextToken = tokens[index];
                    return true;
                }

                nextToken = default;
                return false;
            }

            void SkipGenericParameters()
            {
                if (!TryReadNextToken(out Token start) || start.type != TokenType.GenericStart)
                {
                    return;
                }

                int depth = 1;
                while (depth > 0 && TryReadNextToken(out Token token))
                {
                    if (token.type == TokenType.GenericStart)
                    {
                        depth++;
                    }
                    else if (token.type == TokenType.GenericEnd)
                    {
                        depth--;
                    }
                }
            }
        }

        private static string BuildFullTypeName(Stack<NamespaceInfo> namespaceStack, Stack<string> nestedTypeStack, ReadOnlySpan<char> typeName)
        {
            StringBuilder sb = new();
            if (namespaceStack.Count > 0)
            {
                List<TextValue> namespaces = new(namespaceStack.Count);
                foreach (NamespaceInfo ns in namespaceStack)
                {
                    namespaces.Add(ns.name);
                }

                namespaces.Reverse();
                sb.Append(string.Join(".", namespaces));
            }

            // add parent types (for nested types)
            if (nestedTypeStack.Count > 0)
            {
                List<string> parentTypes = new(nestedTypeStack.Count);
                foreach (string entry in nestedTypeStack)
                {
                    int pipeIndex = entry.LastIndexOf('|');
                    string fullParentName = entry.Substring(0, pipeIndex);
                    int lastSep = fullParentName.LastIndexOfAny(new[] { '.', '+' });
                    string parentTypeName = lastSep >= 0 ? fullParentName.Substring(lastSep + 1) : fullParentName;
                    parentTypes.Add(parentTypeName);
                }

                parentTypes.Reverse();
                if (sb.Length > 0)
                {
                    sb.Append('.');
                }

                sb.Append(string.Join("+", parentTypes));
                sb.Append('+');
                sb.Append(typeName);
            }
            else
            {
                if (sb.Length > 0)
                {
                    sb.Append('.');
                }

                sb.Append(typeName);
            }

            return sb.ToString();
        }

        private static bool IsTypeDeclaration(ReadOnlySpan<char> contentSpan)
        {
            return contentSpan.SequenceEqual("class".AsSpan()) ||
                   contentSpan.SequenceEqual("struct".AsSpan()) ||
                   contentSpan.SequenceEqual("interface".AsSpan()) ||
                   contentSpan.SequenceEqual("record".AsSpan());
        }

        private static List<Token> ReadTokens(ReadOnlySpan<char> sourceCode)
        {
            List<Token> tokens = new();
            int start = 0;
            int position = 0;
            while (position < sourceCode.Length)
            {
                char c = sourceCode[position];
                if (c == '{' || c == '}' || c == ':' || c == ',' || c == '<' || c == '>' || c == ';')
                {
                    if (position > start)
                    {
                        tokens.Add(new Token(start, position - start, TokenType.Content));
                    }

                    TokenType tokenType = c switch
                    {
                        '{' => TokenType.StartScope,
                        '}' => TokenType.EndScope,
                        ':' => TokenType.Colon,
                        ',' => TokenType.Comma,
                        '<' => TokenType.GenericStart,
                        '>' => TokenType.GenericEnd,
                        ';' => TokenType.Semicolon,
                        _ => TokenType.Content
                    };

                    tokens.Add(new Token(position, 1, tokenType));
                    position++;
                    start = position;
                }
                else if (char.IsWhiteSpace(c))
                {
                    if (position > start)
                    {
                        tokens.Add(new Token(start, position - start, TokenType.Content));
                    }

                    position++;
                    start = position;
                }
                else
                {
                    position++;
                }
            }

            if (position > start)
            {
                tokens.Add(new Token(start, position - start, TokenType.Content));
            }

            return tokens;
        }

        private readonly struct NamespaceInfo
        {
            public readonly TextValue name;
            public readonly int scopeDepth;

            public NamespaceInfo(ReadOnlySpan<char> name, int scopeDepth)
            {
                this.name = new(name);
                this.scopeDepth = scopeDepth;
            }
        }

        public class TypeDeclaration
        {
            public readonly TextValue typeName;
            public readonly TextValue fullTypeName;
            public readonly List<TextValue> baseTypes;

            public TypeDeclaration(ReadOnlySpan<char> typeName, ReadOnlySpan<char> fullTypeName, List<TextValue> baseTypes)
            {
                this.typeName = new(typeName);
                this.fullTypeName = new(fullTypeName);
                this.baseTypes = baseTypes;
            }
        }

        private readonly struct Token
        {
            public readonly int start;
            public readonly int length;
            public readonly TokenType type;

            public Token(int start, int length, TokenType type)
            {
                this.start = start;
                this.length = length;
                this.type = type;
            }
        }

        private enum TokenType
        {
            Content,
            StartScope,
            EndScope,
            Colon,
            Comma,
            GenericStart,
            GenericEnd,
            Semicolon
        }
    }
}