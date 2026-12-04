using System;
using System.Collections.Generic;
using System.IO;

namespace Config
{
    public abstract class ConfigRow
    {
        public abstract void Read(BinaryReader reader);

        protected static int ReadInt(BinaryReader reader) => reader.ReadInt32();
        protected static float ReadFloat(BinaryReader reader) => reader.ReadSingle();
        protected static string ReadString(BinaryReader reader) => reader.ReadString();
        protected static bool ReadBoolean(BinaryReader reader) => reader.ReadBoolean();

        protected static T ReadEnum<T>(BinaryReader reader) where T : struct, Enum
        {
            return (T)Enum.Parse(typeof(T), reader.ReadString(), true);
        }

        protected static List<T> ReadList<T>(BinaryReader reader, Func<BinaryReader, T> readElement)
        {
            int count = reader.ReadInt32();
            List<T> result = new List<T>(count);
            for(int i = 0; i < count; i++)
            {
                result.Add(readElement(reader));
            }

            return result;
        }
    }
}
