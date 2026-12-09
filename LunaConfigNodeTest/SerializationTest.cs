using LunaConfigNode.CfgNode;
using LunaConfigNodeTest.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LunaConfigNode;
using LunaConfigNodeTest.Extension;

namespace LunaConfigNodeTest
{
    [TestClass]
    public class SerializationTest
    {
        private static readonly string ExamplesPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "Examples");

        [TestMethod]
        public void TestWriteConfigNode()
        {
            var asUnixStr = Resources.Vessel.Replace(Environment.NewLine, "\n");

            var content = new ConfigNode(asUnixStr);
            var contentAsString = content.ToString().Replace(Environment.NewLine, "\n");
            
            var areEqual = string.Equals(asUnixStr, contentAsString, StringComparison.Ordinal);
            Assert.IsTrue(areEqual);
        }

        [TestMethod]
        public void TestWriteNullConfigNode()
        {
            var asUnixStr = CfgNodeWriter.WriteConfigNode(null);
            Assert.AreEqual(string.Empty,asUnixStr);
        }

        [TestMethod]
        public void TestWriteExamplesSameAsLegacyWriter()
        {
            var files = Directory.GetFiles(ExamplesPath, "*.txt").Concat(Directory.GetFiles(Path.Combine(ExamplesPath, "Others"), "*.txt")).ToList();
            Assert.IsTrue(files.Count > 0, $"No example files found in {ExamplesPath}");

            foreach (var file in files)
            {
                var node = new ConfigNode(File.ReadAllText(file).ToUnixString());
                AssertSameAsLegacyWriter(node, $"File: {Path.GetFileName(file)}");
            }
        }

        [TestMethod]
        public void TestWriteDeeplyNestedConfigNode()
        {
            const int levels = 12;

            var root = new ConfigNode(string.Empty, null);
            root.CreateValue(new CfgNodeValue<string, string>("rootValue", "0"));

            var current = root;
            for (var level = 1; level <= levels; level++)
            {
                var child = new ConfigNode($"LEVEL{level}", null);
                current.AddNode(child);
                child.CreateValue(new CfgNodeValue<string, string>("level", level.ToString()));
                child.CreateValue(new CfgNodeValue<string, string>("name", $"node {level}"));

                //Add an empty sibling so every level has more than one child node
                current.AddNode(new ConfigNode($"EMPTY{level}", null));
                current = child;
            }

            Assert.AreEqual(levels, current.Depth);
            AssertSameAsLegacyWriter(root, "Deeply nested node");

            //The output must still be readable by the parser
            var reparsed = new ConfigNode(root.ToString().ToUnixString());
            Assert.AreEqual(root.ToString(), reparsed.ToString());
        }

        [TestMethod]
        public void TestWriteSmallNestedConfigNode()
        {
            var root = new ConfigNode(string.Empty, null);
            root.CreateValue(new CfgNodeValue<string, string>("a", "1"));
            var part = new ConfigNode("PART", null);
            root.AddNode(part);
            part.CreateValue(new CfgNodeValue<string, string>("b", "2"));
            var module = new ConfigNode("MODULE", null);
            part.AddNode(module);
            module.CreateValue(new CfgNodeValue<string, string>("c", "3"));

            const string expected = "a = 1\nPART\n{\n\tb = 2\n\tMODULE\n\t{\n\t\tc = 3\n\t}\n}";
            Assert.AreEqual(expected, root.ToString().ToUnixString());
            Assert.AreEqual("\tMODULE\n\t{\n\t\tc = 3\n\t}", module.ToString().ToUnixString());
        }

        [TestMethod]
        public void TestWriteNullChildNodes()
        {
            var root = new ConfigNode(string.Empty, null);
            root.CreateValue(new CfgNodeValue<string, string>("a", "1"));
            root.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));

            var part = new ConfigNode("PART", null);
            root.AddNode(part);
            part.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));
            part.CreateValue(new CfgNodeValue<string, string>("b", "2"));
            part.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));

            root.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));

            //A null child is written as an empty line, the trailing ones get trimmed from the root
            Assert.AreEqual("a = 1\n\nPART\n{\n\tb = 2\n\n\n}", root.ToString().ToUnixString());
            AssertSameAsLegacyWriter(root, "Null child nodes");

            var onlyNullChildren = new ConfigNode(string.Empty, null);
            onlyNullChildren.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));
            onlyNullChildren.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));
            Assert.AreEqual(string.Empty, onlyNullChildren.ToString());
            AssertSameAsLegacyWriter(onlyNullChildren, "Only null child nodes");
        }

        [TestMethod]
        public void TestWriteValuesOnlyAndEmptyNodes()
        {
            var emptyRoot = new ConfigNode(string.Empty, null);
            Assert.AreEqual(string.Empty, emptyRoot.ToString());

            var valuesOnly = new ConfigNode(string.Empty, null);
            valuesOnly.CreateValue(new CfgNodeValue<string, string>("a", "1"));
            valuesOnly.CreateValue(new CfgNodeValue<string, string>("b", "2"));
            Assert.AreEqual("a = 1\nb = 2", valuesOnly.ToString().ToUnixString());
            AssertSameAsLegacyWriter(valuesOnly, "Values only");

            //An empty value leaves trailing whitespace that gets trimmed when it is the last line of the root node
            var emptyLastValue = new ConfigNode(string.Empty, null);
            emptyLastValue.CreateValue(new CfgNodeValue<string, string>("a", string.Empty));
            Assert.AreEqual("a =", emptyLastValue.ToString());
            AssertSameAsLegacyWriter(emptyLastValue, "Empty last value");

            var withEmptyNodes = new ConfigNode(string.Empty, null);
            var emptyPart = new ConfigNode("PART", null);
            withEmptyNodes.AddNode(emptyPart);
            emptyPart.AddNode(new ConfigNode("MODULE", null));
            emptyPart.CreateValue(new CfgNodeValue<string, string>("empty", string.Empty));
            Assert.AreEqual("PART\n{\n\tempty = \n\tMODULE\n\t{\n\t}\n}", withEmptyNodes.ToString().ToUnixString());
            AssertSameAsLegacyWriter(withEmptyNodes, "Empty nodes");
        }

        [TestMethod]
        public void TestWriteChildWithoutParent()
        {
            //Not possible through AddNode, but a child can lose its parent and then be written as a root node inside its parent
            var root = new ConfigNode(string.Empty, null);
            var orphan = new ConfigNode("ORPHAN", null);
            root.AddNode(orphan);
            orphan.CreateValue(new CfgNodeValue<string, string>("a", "1"));
            orphan.CreateValue(new CfgNodeValue<string, string>("b", string.Empty));
            orphan.AddNode(new ConfigNode("CHILD", null));
            orphan.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));
            root.CreateValue(new CfgNodeValue<string, string>("c", "3"));
            orphan.Parent = null;

            AssertSameAsLegacyWriter(root, "Child without parent");
        }

        [TestMethod]
        public void TestWriteNodesSameAsLegacyWriter()
        {
            var node = new ConfigNode(Resources.Vessel.ToUnixString());
            node.Nodes.Add(new CfgNodeValue<string, ConfigNode>("NULL", null));

            var builder = new StringBuilder("prefix");
            CfgNodeWriter.WriteNodes(node.Nodes.GetAll(), builder);

            var legacyBuilder = new StringBuilder("prefix");
            LegacyWriteNodes(node.Nodes.GetAll(), legacyBuilder);

            Assert.AreEqual(legacyBuilder.ToString(), builder.ToString());
        }

        private static void AssertSameAsLegacyWriter(ConfigNode node, string message)
        {
            var areEqual = string.Equals(LegacyWriteConfigNode(node), CfgNodeWriter.WriteConfigNode(node), StringComparison.Ordinal);
            Assert.IsTrue(areEqual, $"Output differs from the legacy writer. {message}");
        }

        #region Legacy writer

        //Copy of the writer before it used a single StringBuilder for the whole tree. Used as the reference for the expected output

        private static string LegacyWriteConfigNode(ConfigNode node)
        {
            if (node == null) return string.Empty;

            var builder = new StringBuilder();
            if (node.Depth > 0)
            {
                CfgNodeWriter.InitializeNode(node.Name, node.Depth, builder);
            }

            CfgNodeWriter.WriteValues(node.Values.GetAll(), node.Depth, builder);
            LegacyWriteNodes(node.Nodes.GetAll(), builder);

            if (node.Depth > 0)
            {
                CfgNodeWriter.FinishNode(node.Depth, builder);
            }

            return builder.ToString().TrimEnd();
        }

        private static void LegacyWriteNodes(IEnumerable<CfgNodeValue<string, ConfigNode>> nodes, StringBuilder builder)
        {
            foreach (var keyVal in nodes)
            {
                builder.AppendLine(LegacyWriteConfigNode(keyVal.Value));
            }
        }

        #endregion
    }
}
