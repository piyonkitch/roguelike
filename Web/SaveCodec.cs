using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Maze.Web
{
    // ブラウザ版のセーブの形。BinaryFormatter の代わりに、SaveData からたどれる物をすべて書き出す。
    //  - 同じ物への参照は同じ番号で書くので、複数の階の一覧に入っている Hero や Companion は、読んだあとも1人のまま
    //  - [NonSerialized] の項目は書かない。Random は書かず、読むときに新しく作る
    //  - 項目は名前つきで書く。あとから項目を足しても・消しても、古いセーブを読める（足した項目は 0 か null になる。Windows 版の OptionalField と同じ）
    //  - クラスの名前を変えると、前のセーブは読めなくなる（Renamed に前の名前を書けば読める）
    //  - 読むときに作るのは、このゲームの [Serializable] のクラスと、決まった入れ物だけ
    static class SaveCodec
    {
        const int Magic = 0x56534c52, Version = 1, MaxObjects = 1000000;

        // 名前を変えたクラス: 前の名前 → 今の名前
        static readonly Dictionary<string, string> Renamed = new Dictionary<string, string> {
            { "Hobbit", "Satyr" }, { "CaptiveHobbit", "CaptiveSatyr" },
        };
        static string NewName(string name) { string to; return Renamed.TryGetValue(name, out to) ? to : name; }

        class Shape
        {
            public Type type;
            public string[] names;
            public string kinds;            // 項目ごとの種類（1文字ずつ）
            public FieldInfo[] fields;      // 読むとき、今はもうない項目は null
        }

        //
        // 書く
        //
        public static string Encode(SaveData data)
        {
            var ids = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
            var order = new List<object>();
            var shapes = new List<Shape>();
            var shapeOf = new Dictionary<Type, int>();
            var body = new MemoryStream();
            var w = new BinaryWriter(body, Encoding.UTF8);

            Func<object, int> idOf = o =>
            {
                if (o == null) return 0;
                int id;
                if (!ids.TryGetValue(o, out id)) { order.Add(o); ids[o] = id = order.Count; }
                return id;
            };
            idOf(data);
            for (int i = 0; i < order.Count; i++)       // 書いている間に、たどり着いた物が後ろに増えていく（再帰しないので深くならない）
            {
                object o = order[i];
                Type t = o.GetType();
                if (!shapeOf.ContainsKey(t)) { shapeOf[t] = shapes.Count; shapes.Add(ShapeOf(t)); }
                Shape s = shapes[shapeOf[t]];
                if (s.fields != null)
                    for (int k = 0; k < s.fields.Length; k++) WriteValue(w, s.kinds[k], s.fields[k].GetValue(o), idOf);
                else if (o is IDictionary dict)
                    foreach (DictionaryEntry e in dict) { WriteValue(w, s.kinds[0], e.Key, idOf); WriteValue(w, s.kinds[1], e.Value, idOf); }
                else
                    foreach (object e in (IEnumerable)o) WriteValue(w, s.kinds[0], e, idOf);
            }
            w.Flush();

            var all = new MemoryStream();
            using (var zip = new GZipStream(all, CompressionLevel.Fastest, true))
            using (var h = new BinaryWriter(zip, Encoding.UTF8))
            {
                h.Write(Magic); h.Write(Version);
                h.Write(shapes.Count);
                foreach (Shape s in shapes)
                {
                    h.Write(NameOf(s.type));
                    h.Write(s.kinds);
                    if (s.names != null) foreach (string n in s.names) h.Write(n);
                }
                h.Write(order.Count);
                foreach (object o in order)
                {
                    h.Write(shapeOf[o.GetType()]);
                    if (o is Array a) for (int r = 0; r < a.Rank; r++) h.Write(a.GetLength(r));
                    else if (shapes[shapeOf[o.GetType()]].fields == null) h.Write(CountOf(o));
                }
                h.Write(body.ToArray());
            }
            return Convert.ToBase64String(all.ToArray());
        }

        //
        // 読む。形がおかしければ例外を投げる（途中まで読んだ物は捨てられ、今のゲームには触らない）
        //
        public static SaveData Decode(string text)
        {
            using (var zip = new GZipStream(new MemoryStream(Convert.FromBase64String(text)), CompressionMode.Decompress))
            using (var r = new BinaryReader(zip, Encoding.UTF8))
            {
                if (r.ReadInt32() != Magic || r.ReadInt32() != Version) throw new InvalidDataException("セーブの形式が違う");
                var shapes = new Shape[Limit(r.ReadInt32())];
                for (int i = 0; i < shapes.Length; i++)
                {
                    Type t = TypeOf(r.ReadString());
                    Shape s = shapes[i] = new Shape { type = t, kinds = r.ReadString() };
                    if (!IsGameClass(t)) continue;
                    Shape now = ShapeOf(t);
                    s.fields = new FieldInfo[s.kinds.Length];
                    for (int k = 0; k < s.kinds.Length; k++)
                    {
                        string name = r.ReadString();       // 「クラス名.項目名」
                        int dot = name.IndexOf('.');
                        int at = Array.IndexOf(now.names, NewName(name.Substring(0, dot)) + name.Substring(dot));
                        if (at >= 0 && now.kinds[at] == s.kinds[k]) s.fields[k] = now.fields[at];
                    }
                }

                // 先にすべての物を空で作り、そのあと中身を入れる（互いに参照し合っていてもつながる）
                int count = Limit(r.ReadInt32());
                var objs = new object[count + 1];
                var kindOf = new Shape[count + 1];
                var sizes = new int[count + 1];
                for (int i = 1; i <= count; i++)
                {
                    Shape s = kindOf[i] = shapes[r.ReadInt32()];
                    if (s.type.IsArray)
                    {
                        var len = new int[s.type.GetArrayRank()];
                        for (int d = 0; d < len.Length; d++) len[d] = Limit(r.ReadInt32());
                        objs[i] = Array.CreateInstance(s.type.GetElementType(), len);
                    }
                    else if (s.fields == null) { sizes[i] = Limit(r.ReadInt32()); objs[i] = Activator.CreateInstance(s.type); }
                    else
                    {
                        objs[i] = RuntimeHelpers.GetUninitializedObject(s.type);
                        foreach (FieldInfo f in RandomFields(s.type)) f.SetValue(objs[i], Rng.Create());
                    }
                }
                for (int i = 1; i <= count; i++)
                {
                    Shape s = kindOf[i];
                    object o = objs[i];
                    if (s.fields != null)
                        for (int k = 0; k < s.fields.Length; k++)
                        {
                            object v = ReadValue(r, s.kinds[k], objs);
                            if (s.fields[k] == null) continue;
                            if (s.kinds[k] == 'e') v = Enum.ToObject(s.fields[k].FieldType, v);
                            if (s.kinds[k] == 'm' && v != null) v = MethodOf(s.fields[k], (string)v);
                            s.fields[k].SetValue(o, v);
                        }
                    else if (o is Array a)
                    {
                        int cols = a.Rank == 2 ? a.GetLength(1) : 1;
                        for (int n = 0; n < a.Length; n++)
                        {
                            object v = ReadValue(r, s.kinds[0], objs);
                            if (a.Rank == 2) a.SetValue(v, n / cols, n % cols); else a.SetValue(v, n);
                        }
                    }
                    else
                        for (int n = 0; n < sizes[i]; n++)
                        {
                            object v = ReadValue(r, s.kinds[0], objs);
                            if (o is IDictionary dict) dict.Add(v, ReadValue(r, s.kinds[1], objs));
                            else if (o is HashSet<string> set) set.Add((string)v);
                            else ((IList)o).Add(v);
                        }
                }
                return (SaveData)objs[1];
            }
        }

        // Potion・Scroll の効果の関数（myuse）は、名前で書いてある。項目のあるクラスの static な関数だけを探す
        static Delegate MethodOf(FieldInfo f, string name)
        {
            MethodInfo m = f.DeclaringType.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (m == null) throw new InvalidDataException("知らない効果が入っている: " + name);
            return Delegate.CreateDelegate(f.FieldType, m);
        }

        static int Limit(int n) { if (n < 0 || n > MaxObjects) throw new InvalidDataException("セーブが壊れている"); return n; }
        static int CountOf(object o) { return o is HashSet<string> set ? set.Count : ((ICollection)o).Count; }

        //
        // 値の種類
        //
        static char KindOf(Type t)
        {
            if (t == typeof(int)) return 'i';
            if (t == typeof(bool)) return 'b';
            if (t == typeof(char)) return 'c';
            if (t == typeof(string)) return 's';
            if (t == typeof(float)) return 'f';
            if (t == typeof(double)) return 'd';
            if (t == typeof(long)) return 'l';
            if (t.IsEnum && Enum.GetUnderlyingType(t) == typeof(int)) return 'e';
            if (typeof(Delegate).IsAssignableFrom(t)) return 'm';
            if (!t.IsValueType && (IsGameClass(t) || IsContainer(t))) return 'r';
            throw new NotSupportedException("セーブできない型: " + t);      // 新しい型の項目を足したら、ここと Write/ReadValue に足す
        }

        static void WriteValue(BinaryWriter w, char kind, object v, Func<object, int> idOf)
        {
            switch (kind)
            {
                case 'i': w.Write((int)v); break;
                case 'b': w.Write((bool)v); break;
                case 'c': w.Write((ushort)(char)v); break;
                case 's': w.Write(v != null); if (v != null) w.Write((string)v); break;
                case 'f': w.Write((float)v); break;
                case 'd': w.Write((double)v); break;
                case 'l': w.Write((long)v); break;
                case 'e': w.Write(Convert.ToInt32(v)); break;
                case 'm': w.Write(v != null); if (v != null) w.Write(((Delegate)v).Method.Name); break;
                default: w.Write(idOf(v)); break;
            }
        }

        static object ReadValue(BinaryReader r, char kind, object[] objs)
        {
            switch (kind)
            {
                case 'i': case 'e': return r.ReadInt32();
                case 'b': return r.ReadBoolean();
                case 'c': return (char)r.ReadUInt16();
                case 's': case 'm': return r.ReadBoolean() ? r.ReadString() : null;
                case 'f': return r.ReadSingle();
                case 'd': return r.ReadDouble();
                case 'l': return r.ReadInt64();
                case 'r': return objs[r.ReadInt32()];
                default: throw new InvalidDataException("セーブが壊れている");
            }
        }

        //
        // クラスと項目
        //
        static bool IsGameClass(Type t) { return t.Assembly == typeof(Logic).Assembly && t.IsClass && !t.IsArray && t.IsSerializable && !typeof(Delegate).IsAssignableFrom(t); }
        static bool IsContainer(Type t)
        {
            if (t.IsArray) return t.GetArrayRank() <= 2;
            if (t == typeof(HashSet<string>)) return true;
            if (!t.IsGenericType) return false;
            Type g = t.GetGenericTypeDefinition();
            return g == typeof(List<>) || g == typeof(Dictionary<,>);
        }

        // 親のクラスの項目も含めて、保存する項目を並べる
        static IEnumerable<FieldInfo> AllFields(Type t)
        {
            for (; t != null && t != typeof(object); t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!f.IsNotSerialized) yield return f;
        }
        static IEnumerable<FieldInfo> RandomFields(Type t) { return AllFields(t).Where(f => f.FieldType == typeof(Random)); }

        static readonly Dictionary<Type, Shape> shapeCache = new Dictionary<Type, Shape>();

        static Shape ShapeOf(Type t)
        {
            Shape s;
            if (shapeCache.TryGetValue(t, out s)) return s;
            s = new Shape { type = t };
            if (IsGameClass(t))
            {
                s.fields = AllFields(t).Where(f => f.FieldType != typeof(Random)).ToArray();
                s.names = s.fields.Select(f => f.DeclaringType.Name + "." + f.Name).ToArray();
                s.kinds = new string(s.fields.Select(f => KindOf(f.FieldType)).ToArray());
            }
            else if (t.IsArray) s.kinds = KindOf(t.GetElementType()).ToString();
            else if (IsContainer(t)) s.kinds = new string(t.GetGenericArguments().Select(KindOf).ToArray());
            else throw new NotSupportedException("セーブできない型: " + t);
            return shapeCache[t] = s;
        }

        // 型の名前。入れ物は「List<Entity>」のように書く
        static string NameOf(Type t)
        {
            if (t == typeof(int)) return "int";
            if (t == typeof(string)) return "string";
            if (t.IsArray) return "Array" + t.GetArrayRank() + "<" + NameOf(t.GetElementType()) + ">";
            if (t.IsGenericType) return t.Name.Substring(0, t.Name.IndexOf('`')) + "<" + string.Join(",", t.GetGenericArguments().Select(NameOf)) + ">";
            return t.Name;
        }

        static Type TypeOf(string name)
        {
            if (name == "int") return typeof(int);
            if (name == "string") return typeof(string);
            int lt = name.IndexOf('<');
            if (lt < 0)
            {
                Type t = typeof(Logic).Assembly.GetType("Maze." + NewName(name));
                if (t == null || !IsGameClass(t)) throw new InvalidDataException("知らない物が入っている: " + name);
                return t;
            }
            string inner = name.Substring(lt + 1, name.Length - lt - 2);
            switch (name.Substring(0, lt))
            {
                case "Array1": return TypeOf(inner).MakeArrayType();
                case "Array2": return TypeOf(inner).MakeArrayType(2);
                case "List": return typeof(List<>).MakeGenericType(TypeOf(inner));
                case "HashSet": return typeof(HashSet<>).MakeGenericType(TypeOf(inner));
                case "Dictionary": int c = inner.IndexOf(','); return typeof(Dictionary<,>).MakeGenericType(TypeOf(inner.Substring(0, c)), TypeOf(inner.Substring(c + 1)));
                default: throw new InvalidDataException("知らない物が入っている: " + name);
            }
        }
    }
}
