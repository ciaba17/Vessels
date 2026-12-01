using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Vessels.Tests.EditMode
{
    /// <summary>
    /// Guards the project's assembly layout: every gameplay module has its own assembly,
    /// Core depends on no other project assembly, and the dependency graph stays acyclic.
    /// </summary>
    public class AssemblyGraphTests
    {
        private const string ProjectAssemblyPrefix = "Vessels.";
        private const string CoreAssemblyName = "Vessels.Core";
        private const string ScriptsFolder = "Scripts";

        private static readonly string[] RequiredAssemblies =
        {
            "Vessels.Core",
            "Vessels.Ship",
            "Vessels.Roles",
            "Vessels.Combat",
            "Vessels.Networking",
            "Vessels.UI",
        };

        [Serializable]
        private class AssemblyDefinition
        {
            public string name;
            public string[] references;
        }

        private static Dictionary<string, string[]> LoadProjectAssemblyGraph()
        {
            var scriptsPath = Path.Combine(Application.dataPath, ScriptsFolder);
            return Directory
                .GetFiles(scriptsPath, "*.asmdef", SearchOption.AllDirectories)
                .Select(path => JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path)))
                .ToDictionary(
                    asmdef => asmdef.name,
                    asmdef => (asmdef.references ?? Array.Empty<string>())
                        .Where(reference => reference.StartsWith(ProjectAssemblyPrefix, StringComparison.Ordinal))
                        .ToArray());
        }

        [Test]
        public void AllRequiredAssembliesExist()
        {
            var graph = LoadProjectAssemblyGraph();

            CollectionAssert.IsSubsetOf(RequiredAssemblies, graph.Keys);
        }

        [Test]
        public void CoreDependsOnNoOtherProjectAssembly()
        {
            var graph = LoadProjectAssemblyGraph();

            CollectionAssert.IsEmpty(graph[CoreAssemblyName]);
        }

        [Test]
        public void ProjectAssemblyGraphIsAcyclic()
        {
            var graph = LoadProjectAssemblyGraph();
            var finished = new HashSet<string>();
            var inProgress = new HashSet<string>();

            foreach (var assembly in graph.Keys)
            {
                AssertNoCycleFrom(assembly, graph, inProgress, finished);
            }
        }

        private static void AssertNoCycleFrom(
            string assembly,
            IReadOnlyDictionary<string, string[]> graph,
            ISet<string> inProgress,
            ISet<string> finished)
        {
            if (finished.Contains(assembly))
            {
                return;
            }

            Assert.IsTrue(inProgress.Add(assembly), $"Assembly dependency cycle through {assembly}");

            if (graph.TryGetValue(assembly, out var references))
            {
                foreach (var reference in references)
                {
                    AssertNoCycleFrom(reference, graph, inProgress, finished);
                }
            }

            inProgress.Remove(assembly);
            finished.Add(assembly);
        }
    }
}
