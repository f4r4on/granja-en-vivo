using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GranjaEnVivo
{
    /// <summary>Objeto JSON que conserva el orden de sus campos.</summary>
    public class Obj : Dictionary<string, object>
    {
        public Obj Con(string clave, object valor) { this[clave] = valor; return this; }
    }

    public static class Json
    {
        public static string Texto(object o) { var sb = new StringBuilder(4096); Escribir(sb, o); return sb.ToString(); }

        private static void Escribir(StringBuilder sb, object o)
        {
            if (o == null) { sb.Append("null"); return; }
            var s = o as string;
            if (s != null) { Cadena(sb, s); return; }
            if (o is bool) { sb.Append((bool)o ? "true" : "false"); return; }
            if (o is double || o is float)
            {
                double d = Convert.ToDouble(o, CultureInfo.InvariantCulture);
                sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : Math.Round(d, 3).ToString(CultureInfo.InvariantCulture));
                return;
            }
            var dic = o as IDictionary;
            if (dic != null)
            {
                sb.Append('{'); bool primero = true;
                foreach (DictionaryEntry e in dic)
                {
                    if (!primero) sb.Append(','); primero = false;
                    Cadena(sb, Convert.ToString(e.Key, CultureInfo.InvariantCulture)); sb.Append(':'); Escribir(sb, e.Value);
                }
                sb.Append('}'); return;
            }
            var lista = o as IEnumerable;
            if (lista != null)
            {
                sb.Append('['); bool primero = true;
                foreach (object e in lista) { if (!primero) sb.Append(','); primero = false; Escribir(sb, e); }
                sb.Append(']'); return;
            }
            sb.Append(Convert.ToString(o, CultureInfo.InvariantCulture));
        }

        private static void Cadena(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 32 || c == 0x2028 || c == 0x2029) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }
    }
}
