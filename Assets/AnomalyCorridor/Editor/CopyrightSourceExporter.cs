using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace AnomalyCorridor.EditorTools
{
    /// <summary>
    /// 电子软著源代码自动排版导出工具：
    /// 按中国版权保护中心要求，自动汇总项目 C# 源码、去除空行、每页 50 行，
    /// 超过 60 页时自动截取前 30 页 + 后 30 页，一键输出可直接转 PDF 的文档。
    /// </summary>
    public static class CopyrightSourceExporter
    {
        private const int LinesPerPage = 50;
        private const int HalfPages = 30; // 前30页 + 后30页 = 60页 (3000行)

        [MenuItem("异常回廊/2. 导出电子软著源代码文档 (自动排版)", false, 2)]
        public static void ExportCopyrightSource()
        {
            string scriptsRoot = Path.Combine(Application.dataPath, "AnomalyCorridor/Scripts");
            if (!Directory.Exists(scriptsRoot))
            {
                EditorUtility.DisplayDialog("未找到源码目录", $"未找到目录：{scriptsRoot}", "确定");
                return;
            }

            string[] files = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            System.Array.Sort(files);

            List<string> allLines = new List<string>();
            foreach (string file in files)
            {
                string[] rawLines = File.ReadAllLines(file, Encoding.UTF8);
                foreach (string line in rawLines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    allLines.Add(line.Replace("\t", "    "));
                }
            }

            int maxLines = LinesPerPage * HalfPages * 2; // 3000行
            List<string> selected = new List<string>();
            if (allLines.Count <= maxLines)
            {
                selected.AddRange(allLines);
            }
            else
            {
                int half = LinesPerPage * HalfPages;
                selected.AddRange(allLines.GetRange(0, half));
                selected.AddRange(allLines.GetRange(allLines.Count - half, half));
            }

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < selected.Count; i++)
            {
                sb.AppendLine(selected[i]);
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outPath = Path.Combine(projectRoot, "软著源代码_异常回廊V1.0.txt");
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(true));

            int pageCount = Mathf.CeilToInt((float)selected.Count / LinesPerPage);
            EditorUtility.RevealInFinder(outPath);
            EditorUtility.DisplayDialog(
                "软著源代码导出成功！",
                $"共扫描 {files.Length} 个 C# 文件，总计 {allLines.Count} 行有效代码。\n" +
                $"已按版权中心规范输出 {selected.Count} 行（约 {pageCount} 页）至：\n{outPath}\n\n" +
                "下一步：用 Word/WPS 打开粘贴，设置小五号宋体、固定行距 12 磅，加上页眉“异常回廊游戏软件 V1.0”和页码，导出 PDF 即可提交中国版权保护中心官网！",
                "明白了");
        }
    }
}
