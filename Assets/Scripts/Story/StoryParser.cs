using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace OneWingedHuman
{
    /// <summary>
    /// Membaca file naskah (.txt) menjadi daftar StoryNode.
    /// Format & daftar perintah dijelaskan di Assets/Resources/Story/README_FORMAT.txt
    /// </summary>
    public static class StoryParser
    {
        static readonly HashSet<string> Commands = new HashSet<string>
        {
            "BG", "CENTER", "SHOW", "HIDE", "CHOICE", "LABEL", "GOTO",
            "ITEM", "SECRETITEM", "GALLERY", "BGM", "SFX", "HIDDEN", "END", "WAIT",
            "POINTCLICK", "POPUP", "IFITEM", "PUZZLE", "PASSWORD", "POPUPTAP", "SKIN", "ENDING", "CREDITS", "BOXTEXT", "FADEOUT", "PATTERN"
        };

        public static List<StoryNode> Parse(string content)
        {
            List<StoryNode> list = new List<StoryNode>();
            if (string.IsNullOrEmpty(content)) return list;

            string[] lines = content.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i].Trim();
                if (raw.Length == 0) continue;
                if (raw[0] == '\uFEFF') raw = raw.Substring(1).Trim();
                if (raw.Length == 0 || raw.StartsWith("#")) continue;

                int colon = raw.IndexOf(':');
                string key = colon < 0 ? raw : raw.Substring(0, colon).Trim();
                string value = colon < 0 ? "" : raw.Substring(colon + 1).Trim();
                string cmd = key.ToUpperInvariant();

                StoryNode node = new StoryNode();
                node.sourceLine = i + 1;

                if (Commands.Contains(cmd))
                {
                    if (!ParseCommand(node, cmd, value)) continue;
                }
                else
                {
                    if (colon < 0)
                    {
                        Debug.LogWarning("[Story] Baris " + (i + 1) + " tidak dikenali: " + raw);
                        continue;
                    }
                    ParseSay(node, key, value);
                }
                list.Add(node);
            }
            return list;
        }

        static bool ParseCommand(StoryNode n, string cmd, string value)
        {
            switch (cmd)
            {
                case "BG": n.type = NodeType.Bg; n.arg = value; return true;
                case "CENTER": n.type = NodeType.Center; n.text = value; return true;
                case "HIDE": n.type = NodeType.Hide; return true;
                case "LABEL": n.type = NodeType.Label; n.arg = value; return true;
                case "GOTO": n.type = NodeType.Goto; n.arg = value; return true;
                case "BGM": n.type = NodeType.Bgm; n.arg = value; return true;
                case "SFX": n.type = NodeType.Sfx; n.arg = value; return true;
                case "HIDDEN": n.type = NodeType.Hidden; n.arg = value; return true;
                case "END": n.type = NodeType.End; n.arg = value; return true;
                case "GALLERY": n.type = NodeType.Gallery; n.arg = value; return true;
                case "ITEM": n.type = NodeType.Item; n.arg = value; n.secret = false; return true;
                case "SECRETITEM": n.type = NodeType.Item; n.arg = value; n.secret = true; return true;
                case "POINTCLICK": n.type = NodeType.PointClick; n.arg = value; return true;
                case "POPUP": n.type = NodeType.Popup; n.arg = value; return true;
                case "PUZZLE": n.type = NodeType.Puzzle; n.arg = value; return true;
                case "PASSWORD": n.type = NodeType.Password; n.arg = value; return true;
                case "SKIN": n.type = NodeType.Skin; n.arg = value; return true;
                case "CREDITS": n.type = NodeType.Credits; return true;
                case "BOXTEXT": n.type = NodeType.BoxText; n.text = value; return true;
                case "FADEOUT": n.type = NodeType.FadeOut; n.number = ParseFloat(value); return true;
                case "PATTERN": n.type = NodeType.Pattern; n.arg = value; return true;
                case "ENDING":
                    {
                        // ENDING: good=LABEL bad=LABEL secret=LABEL
                        n.type = NodeType.Ending;
                        n.choices = new List<ChoiceOption>();
                        string[] parts = value.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int i = 0; i < parts.Length; i++)
                        {
                            int eq = parts[i].IndexOf('=');
                            if (eq <= 0) continue;
                            ChoiceOption o = new ChoiceOption();
                            o.text = parts[i].Substring(0, eq).Trim().ToLowerInvariant();
                            o.label = parts[i].Substring(eq + 1).Trim();
                            n.choices.Add(o);
                        }
                        return n.choices.Count > 0;
                    }
                case "POPUPTAP": n.type = NodeType.PopupTap; n.arg = value; return true;
                case "IFITEM":
                    {
                        n.type = NodeType.IfItem;
                        int arrow = value.IndexOf("=>", StringComparison.Ordinal);
                        if (arrow < 0)
                        {
                            Debug.LogWarning("[Story] Baris " + n.sourceLine + ": IFITEM harus berbentuk 'IFITEM: NamaItem => LABEL'.");
                            return false;
                        }
                        n.arg = value.Substring(0, arrow).Trim();
                        n.arg2 = value.Substring(arrow + 2).Trim();
                        return true;
                    }
                case "WAIT":
                    n.type = NodeType.Wait;
                    n.number = ParseFloat(value);
                    return true;
                case "SHOW":
                    {
                        n.type = NodeType.Show;
                        string[] parts = value.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 0)
                        {
                            Debug.LogWarning("[Story] Baris " + n.sourceLine + ": SHOW butuh nama karakter.");
                            return false;
                        }
                        n.arg = parts[0];
                        string expr = "default";
                        if (parts.Length > 1) expr = string.Join("_", parts, 1, parts.Length - 1);
                        n.arg2 = expr.ToLowerInvariant();
                        return true;
                    }
                case "CHOICE":
                    {
                        n.type = NodeType.Choice;
                        n.choices = new List<ChoiceOption>();
                        string[] opts = value.Split('|');
                        for (int i = 0; i < opts.Length; i++)
                        {
                            int arrow = opts[i].IndexOf("=>", StringComparison.Ordinal);
                            if (arrow < 0)
                            {
                                Debug.LogWarning("[Story] Baris " + n.sourceLine + ": pilihan harus berbentuk 'teks => label'.");
                                continue;
                            }
                            ChoiceOption o = new ChoiceOption();
                            o.text = opts[i].Substring(0, arrow).Trim();
                            o.label = opts[i].Substring(arrow + 2).Trim();
                            int hash = o.label.IndexOf('#');
                            if (hash >= 0)
                            {
                                o.tag = o.label.Substring(hash + 1).Trim().ToLowerInvariant();
                                o.label = o.label.Substring(0, hash).Trim();
                            }
                            n.choices.Add(o);
                        }
                        return n.choices.Count > 0;
                    }
            }
            return false;
        }

        static void ParseSay(StoryNode n, string key, string value)
        {
            n.type = NodeType.Say;
            n.text = value;

            int brace = key.IndexOf('{');
            if (brace < 0)
            {
                n.speaker = key.Trim();
                return;
            }

            n.speaker = key.Substring(0, brace).Trim();
            string tags = key.Substring(brace + 1).TrimEnd('}', ' ');
            string[] items = tags.Split(new char[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < items.Length; i++)
            {
                string tag = items[i].Trim();
                string tagKey = tag;
                string tagVal = "";
                int eq = tag.IndexOf('=');
                if (eq >= 0)
                {
                    tagKey = tag.Substring(0, eq).Trim();
                    tagVal = tag.Substring(eq + 1).Trim();
                }
                switch (tagKey.ToLowerInvariant())
                {
                    case "blur": n.blur = true; break;
                    case "blurall": n.blur = true; n.blurAll = true; break;
                    case "sfx": n.sfx = tagVal; break;
                    case "silent": n.silent = ParseFloat(tagVal); break;
                    case "crack":
                        {
                            int c;
                            n.crack = int.TryParse(tagVal, out c) ? c : -1;
                            break;
                        }
                }
            }
        }

        static float ParseFloat(string s)
        {
            float f;
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) return f;
            return 0f;
        }
    }
}
