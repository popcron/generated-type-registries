using System;

namespace TypeRegistries
{
    internal unsafe struct TextValue : IEquatable<TextValue>
    {
        public const int Capacity = 255;

        private Buffer256 buffer;

        public readonly int Length
        {
            get
            {
                fixed (Buffer256* bufferPointer = &buffer)
                {
                    byte* bytes = (byte*)bufferPointer;
                    return bytes[Capacity];
                }
            }
        }

        public TextValue(ReadOnlySpan<char> text)
        {
            buffer = default;
            fixed (Buffer256* bufferPointer = &buffer)
            {
                byte* bytes = (byte*)bufferPointer;
                int length = Math.Min(text.Length, Capacity);
                for (int i = 0; i < length; i++)
                {
                    bytes[i] = (byte)text[i];
                }

                bytes[Capacity] = (byte)length;
            }
        }

        public readonly override string ToString()
        {
            fixed (Buffer256* bufferPointer = &buffer)
            {
                Span<char> buffer = stackalloc char[Capacity];
                byte* bytes = (byte*)bufferPointer;
                int length = bytes[Capacity];
                for (int i = 0; i < length; i++)
                {
                    buffer[i] = (char)bytes[i];
                }

                return buffer.Slice(0, length).ToString();
            }
        }

        public readonly override bool Equals(object obj)
        {
            return obj is TextValue otherText && Equals(otherText);
        }

        public readonly bool Equals(TextValue otherText)
        {
            fixed (Buffer256* bufferPointer = &buffer)
            {
                Buffer256* otherBufferPointer = &otherText.buffer;
                byte* bytes = (byte*)bufferPointer;
                byte* otherBytes = (byte*)otherBufferPointer;
                int thisLength = bytes[Capacity];
                if (thisLength != otherBytes[Capacity])
                {
                    return false;
                }

                ReadOnlySpan<byte> thisSpan = new(bytes, thisLength);
                ReadOnlySpan<byte> otherSpan = new(otherBytes, thisLength);
                return thisSpan.SequenceEqual(otherSpan);
            }
        }

        public readonly bool Equals(string other)
        {
            return Equals(other.AsSpan());
        }

        public readonly bool Equals(ReadOnlySpan<char> other)
        {
            fixed (Buffer256* bufferPointer = &buffer)
            {
                byte* bytes = (byte*)bufferPointer;
                int thisLength = bytes[Capacity];
                if (thisLength != other.Length)
                {
                    return false;
                }

                for (int i = 0; i < thisLength; i++)
                {
                    if (bytes[i] != (byte)other[i])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public readonly bool EndsWith(ReadOnlySpan<char> other)
        {
            fixed (Buffer256* bufferPointer = &buffer)
            {
                byte* bytes = (byte*)bufferPointer;
                int thisLength = bytes[Capacity];
                if (other.Length > thisLength)
                {
                    return false;
                }

                for (int i = 0; i < other.Length; i++)
                {
                    if ((char)bytes[thisLength - other.Length + i] != other[i])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public readonly override int GetHashCode()
        {
            Span<byte> span = stackalloc byte[Capacity];
            int length = CopyTo(span);
            HashCode hashCode = new();
            for (int i = 0; i < length; i++)
            {
                hashCode.Add(span[i]);
            }

            return hashCode.ToHashCode();
        }

        public readonly int CopyTo(Span<byte> destination)
        {
            fixed (Buffer256* bufferPointer = &buffer)
            {
                byte* bytes = (byte*)bufferPointer;
                int length = bytes[Capacity];
                new Span<byte>(bytes, length).CopyTo(destination);
                return length;
            }
        }

        public static bool operator ==(TextValue left, TextValue right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(TextValue left, TextValue right)
        {
            return !left.Equals(right);
        }

        private struct Buffer32
        {
            public ulong a;
            public ulong b;
            public ulong c;
            public ulong d;
        }

        private struct Buffer64
        {
            public Buffer32 a;
            public Buffer32 b;
        }

        private struct Buffer128
        {
            public Buffer64 a;
            public Buffer64 b;
        }

        private struct Buffer256
        {
            public Buffer128 a;
            public Buffer128 b;
        }
    }
}