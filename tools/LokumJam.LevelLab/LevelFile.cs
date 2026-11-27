using System.Linq;
using System.Text;
using LokumJam.Core.Data;

namespace LokumJam.LevelLab
{
    /// <summary>Bölüm dosyasını depodaki elle yazılmış dosyalarla aynı, satır başına bir öğe düzeninde yazar.</summary>
    static class LevelFile
    {
        public static string Format(LevelData d)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"    \"version\": {d.version},");
            sb.AppendLine($"    \"id\": \"{d.id}\",");
            sb.AppendLine($"    \"name\": \"{d.name}\",");
            if (!string.IsNullOrEmpty(d.hint)) sb.AppendLine($"    \"hint\": \"{d.hint}\",");
            sb.AppendLine($"    \"width\": {d.width},");
            sb.AppendLine($"    \"height\": {d.height},");
            sb.AppendLine($"    \"moveLimit\": {d.moveLimit},");
            List(sb, "walls", d.walls.Select(w => $"{{ \"x\": {w.x}, \"y\": {w.y} }}"), ",");
            List(sb, "blocks", d.blocks.Select(b =>
                $"{{ \"id\": {b.id}, \"color\": \"{b.color}\", \"x\": {b.x}, \"y\": {b.y}, \"shape\": [{string.Join(", ", b.shape.Select(r => $"\"{r}\""))}]{(b.key ? ", \"key\": true" : "")}{(string.IsNullOrEmpty(b.kind) ? "" : $", \"kind\": \"{b.kind}\"")} }}"), ",");
            List(sb, "gates", d.gates.Select(g =>
                $"{{ \"side\": \"{g.side}\", \"start\": {g.start}, \"length\": {g.length}, \"color\": \"{g.color}\"{(g.locked ? ", \"locked\": true" : "")} }}"), "");
            sb.AppendLine("}");
            return sb.ToString();
        }

        static void List(StringBuilder sb, string name, System.Collections.Generic.IEnumerable<string> items, string trailing)
        {
            var list = items.ToList();
            if (list.Count == 0) { sb.AppendLine($"    \"{name}\": []{trailing}"); return; }
            sb.AppendLine($"    \"{name}\": [");
            for (int i = 0; i < list.Count; i++)
                sb.AppendLine($"        {list[i]}{(i < list.Count - 1 ? "," : "")}");
            sb.AppendLine($"    ]{trailing}");
        }
    }
}
