using LunaConfigNode.CfgNode;
using System.Collections.Generic;
using System.Text;

namespace LunaConfigNode
{
    public static class CfgNodeWriter
    {
        public static string WriteConfigNode(ConfigNode node)
        {
            if (node == null) return string.Empty;

            //Write the whole tree into a single builder. Building a separate string for every node and copying it
            //into its parent made a node N levels deep be copied N times, which blows up on big, deeply nested trees
            var builder = new StringBuilder();
            AppendConfigNode(node, builder);

            return builder.ToString();
        }

        public static void WriteNodes(IEnumerable<CfgNodeValue<string, ConfigNode>> nodes, StringBuilder builder)
        {
            foreach (var keyVal in nodes)
            {
                //A null node is written as an empty line
                if (keyVal.Value != null)
                {
                    AppendConfigNode(keyVal.Value, builder);
                }

                builder.AppendLine();
            }
        }

        public static void WriteValues(IEnumerable<CfgNodeValue<string, string>> values, int nodeDepth, StringBuilder builder)
        {
            foreach (var value in values)
            {
                GetFieldTabbing(nodeDepth, builder);
                builder.AppendLine(value.ToString());
            }
        }

        public static void GetFieldTabbing(int ownerNodeDepth, StringBuilder builder)
        {
            for (var i = 0; i < ownerNodeDepth; i++)
            {
                builder.Append('\t');
            }
        }

        public static void GetNodeTabbing(int nodeDepth, StringBuilder builder)
        {
            for (var i = 0; i < nodeDepth - 1; i++)
            {
                builder.Append('\t');
            }
        }

        public static void InitializeNode(string nodeName, int nodeDepth, StringBuilder builder)
        {
            GetNodeTabbing(nodeDepth, builder);
            builder.AppendLine(nodeName);
            GetNodeTabbing(nodeDepth, builder);
            builder.AppendLine(CfgNodeConstants.OpenNodeSymbol);
        }

        public static void FinishNode(int nodeDepth, StringBuilder builder)
        {
            GetNodeTabbing(nodeDepth, builder);
            builder.Append(CfgNodeConstants.CloseNodeSymbol);
        }

        /// <summary>
        /// Appends the given (not null) node and all its children to the builder.
        /// The appended text is the node's text without trailing whitespace, exactly like it would be if the node was written on its own
        /// </summary>
        private static void AppendConfigNode(ConfigNode node, StringBuilder builder)
        {
            var nodeStart = builder.Length;

            var depth = node.Depth;
            if (depth > 0) //When we are in a subnode initialize it
            {
                InitializeNode(node.Name, depth, builder);
            }

            WriteValues(node.Values.GetAll(), depth, builder);
            WriteNodes(node.Nodes.GetAll(), builder);

            if (depth > 0)
            {
                FinishNode(depth, builder);
            }

            TrimEnd(builder, nodeStart);
        }

        /// <summary>
        /// Removes the trailing whitespace of the builder in place, without going before the given start index.
        /// This gives the same result as calling string.TrimEnd() on the text that was appended from that index
        /// </summary>
        private static void TrimEnd(StringBuilder builder, int startIndex)
        {
            var length = builder.Length;
            while (length > startIndex && IsTrimmedByTrimEnd(builder[length - 1]))
            {
                length--;
            }

            builder.Length = length;
        }

        /// <summary>
        /// Tells if string.TrimEnd() would remove the given character.
        /// We ask string.TrimEnd() directly instead of using char.IsWhiteSpace() because the characters that it removes
        /// are not the same in every .NET version (.NET 3.5 also trims some characters that char.IsWhiteSpace() rejects).
        /// This only runs for the last characters of a node, normally a single "}" or a newline, so it costs almost nothing
        /// </summary>
        private static bool IsTrimmedByTrimEnd(char character)
        {
            //Printable ASCII characters (like the "}" that closes every subnode) are never trimmed, so skip the string allocation for them
            if (character > ' ' && character < '\u007F') return false;

            return character.ToString().TrimEnd().Length == 0;
        }
    }
}
