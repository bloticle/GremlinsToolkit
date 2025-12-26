// "advanced" random access file manipulator
// probably inefficient
using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace GremlinsToolkit.EpicMickeyLib.Internal
{
    class FileManipulator
    {
        public enum EndianType
        {
            Big,
            Little
        }

        private List<byte> data;
        private EndianType endian;
        private int position;

        public FileManipulator(byte[] inputData, EndianType endianType = EndianType.Big)
        {
            data = inputData.ToList();
            endian = endianType;
            position = 0;

        }

        public void Seek(int offset)
        {
            if (offset < 0)
                throw new ArgumentOutOfRangeException("Attempted to seek outside the bounds of the data.");
            position = offset;
        }

        public void Move(int amount)
        {
            Seek(position + amount);
        }

        public int Tell()
        {
            return position;
        }

        public void Align(int alignment = 4)
        {
            int pos = Tell();
            if (pos % alignment != 0)
            {
                Seek(pos + (alignment - (pos % alignment)));
            }
        }

        public void Pad(int alignment = 4)
        {
            // similar to Align, but writes zeros instead of just seeking
            int pos = Tell();
            if (pos % alignment != 0)
            {
                int paddingSize = alignment - (pos % alignment);
                for (int i = 0; i < paddingSize; i++)
                {
                    WriteU8(0);
                }
            }
        }

        public byte[] ReadBytes(int size, bool reverseWithEndianess = false)
        {
            if (position + size > data.Count)
                throw new EndOfStreamException("Attempted to read beyond the end of the data.");
            byte[] result = data.GetRange(position, size).ToArray();
            position += size;
            if (reverseWithEndianess && endian == EndianType.Big)
                Array.Reverse(result);
            return result;
        }

        public byte ReadU8()
        {
            return ReadBytes(1)[0];
        }

        public ushort ReadU16()
        {
            return BitConverter.ToUInt16(ReadBytes(2, true), 0);
        }

        public uint ReadU32()
        {
            return BitConverter.ToUInt32(ReadBytes(4, true), 0);
        }

        public ulong ReadU64()
        {
            return BitConverter.ToUInt64(ReadBytes(8, true), 0);
        }

        public sbyte ReadS8()
        {
            return (sbyte)ReadBytes(1)[0];
        }

        public short ReadS16()
        {
            return BitConverter.ToInt16(ReadBytes(2, true), 0);
        }

        public int ReadS32()
        {
            return BitConverter.ToInt32(ReadBytes(4, true), 0);
        }

        public long ReadS64()
        {
            return BitConverter.ToInt64(ReadBytes(8, true), 0);
        }

        public float ReadF32()
        {
            return BitConverter.ToSingle(ReadBytes(4, true), 0);
        }

        public double ReadF64()
        {
            return BitConverter.ToDouble(ReadBytes(8, true), 0);
        }

        public string ReadNullTerminatedString()
        {
            List<byte> stringBytes = new List<byte>();
            byte b;
            while ((b = ReadU8()) != 0)
            {
                stringBytes.Add(b);
            }
            return Encoding.UTF8.GetString(stringBytes.ToArray());
        }

        public string ReadString(int length)
        {
            byte[] stringBytes = ReadBytes(length);
            return Encoding.UTF8.GetString(stringBytes).TrimEnd('\0');
        }

        public string ReadEndianDependentString()
        {
            byte[] stringBytes = ReadBytes(4);
            if (endian == EndianType.Little)
                Array.Reverse(stringBytes);
            return Encoding.UTF8.GetString(stringBytes).Replace("\0", "");
        }

        public string ReadJPSString()
        {
            byte size = ReadU8();
            byte textLength = ReadU8();
            string text = ReadNullTerminatedString();
            Align();
            return text;
        }

        public bool ReadJPSBoolean()
        {
            return ReadU32() == 0xFF_FF_FF_FF;
        }

        public UInt16 ReadJPSUInt16()
        {
            UInt16 value = ReadU16();
            Move(2); // skip padding
            return value;
        }

        public void WriteBytes(byte[] bytes, bool reverseWithEndianess = false)
        {
            if (reverseWithEndianess && endian == EndianType.Big)
                Array.Reverse(bytes);
            for (int i = 0; i < bytes.Length; i++)
            {
                if (position + i < data.Count)
                    data[position + i] = bytes[i];
                else
                    data.Add(bytes[i]);
            }
            position += bytes.Length;
        }

        public void WriteU8(byte value)
        {
            WriteBytes(new byte[] { value });
        }

        public void WriteU16(ushort value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteU32(uint value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteU64(ulong value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteS8(sbyte value)
        {
            WriteBytes(new byte[] { (byte)value });
        }

        public void WriteS16(short value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteS32(int value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteS64(long value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteF32(float value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteF64(double value)
        {
            WriteBytes(BitConverter.GetBytes(value), true);
        }

        public void WriteString(string value)
        {
            byte[] stringBytes = Encoding.UTF8.GetBytes(value);
            WriteBytes(stringBytes);
        }

        public void WriteNullTerminatedString(string value)
        {
            WriteString(value);
            WriteU8(0); // null terminator
        }

        public void WriteEndianDependentString(string value)
        {
            value = value.PadRight(4, '\0');
            byte[] stringBytes = Encoding.UTF8.GetBytes(value);
            if (endian == EndianType.Little)
                Array.Reverse(stringBytes);
            WriteBytes(stringBytes);
        }

        public void WriteJPSString(string value)
        {
            int textLength = value.Length;
            if (textLength > 0)
                textLength += 1; // account for null terminator
            int size = textLength + 2; // account for size and text length bytes
            // align size to 4
            size = (size + 3) & ~3;
            // write size and text length
            WriteU8((byte)size);
            WriteU8((byte)textLength);
            WriteNullTerminatedString(value);
            Pad();
        }

        public void WriteJPSBoolean(bool value)
        {
            if (value)
                WriteU32(0xFF_FF_FF_FF);
            else
                WriteU32(0x00_00_00_00);
        }

        public void SetEndianFromString(string endianString)
        {
            endianString = endianString.ToLower();
            if (endianString == "big")
                endian = EndianType.Big;
            else if (endianString == "little")
                endian = EndianType.Little;
            else
                throw new ArgumentException("Invalid endian string.");
        }

        // to path
        public void SaveToFile(string path)
        {
            File.WriteAllBytes(path, data.ToArray());
        }

        // from path
        public static FileManipulator LoadFromFile(string path, EndianType endianType = EndianType.Big)
        {
            byte[] fileData = File.ReadAllBytes(path);
            return new FileManipulator(fileData, endianType);
        }

        public uint Size()
        {
            return (uint)data.Count;
        }
    }
}