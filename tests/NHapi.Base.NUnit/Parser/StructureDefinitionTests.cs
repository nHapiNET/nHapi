namespace NHapi.Base.NUnit.Parser
{
    using System;
    using System.Collections.Generic;
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Parser;

    [TestFixture]
    public class StructureDefinitionTests
    {
        private const int ThreadCount = 16;

        private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(30);

        // Matches Java HAPI StructureDefinition.getAllPossibleFirstChildren: after a run of choice
        // elements, the first non-choice sibling is also added before the loop stops.
        #region GetAllPossibleFirstChildren
        [Test]
        public void GetAllPossibleFirstChildren_RequiredFirstChild_StopsAtRequiredChild()
        {
            // Arrange
            var group = CreateGroup(
                "ORDER_DETAIL",
                CreateSegment("OBR", required: true),
                CreateSegment("RXO", required: true),
                CreateSegment("NTE", repeating: true));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "ORDER_DETAIL", "OBR" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_OptionalChildren_IncludesAllUntilRequiredChild()
        {
            // Arrange
            var group = CreateGroup(
                "GROUP",
                CreateSegment("NTE", repeating: true),
                CreateSegment("DG1"),
                CreateSegment("OBR", required: true),
                CreateSegment("OBX"));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "GROUP", "NTE", "DG1", "OBR" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_RequiredChoiceChildren_IncludesEveryChoiceAndNextSibling()
        {
            // Arrange
            var group = CreateGroup(
                "ORDER_DETAIL",
                CreateSegment("OBR", required: true, choice: true),
                CreateSegment("RQD", required: true, choice: true),
                CreateSegment("RQ1", required: true, choice: true),
                CreateSegment("RXO", required: true, choice: true),
                CreateSegment("ODS", required: true, choice: true),
                CreateSegment("ODT", required: true, choice: true),
                CreateSegment("NTE", repeating: true),
                CreateSegment("DG1", repeating: true));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(
                result,
                Is.EquivalentTo(new[] { "ORDER_DETAIL", "OBR", "RQD", "RQ1", "RXO", "ODS", "ODT", "NTE" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_OptionalChildBeforeChoice_IncludesOptionalChildEveryChoiceAndNextSibling()
        {
            // Arrange
            var group = CreateGroup(
                "GROUP",
                CreateSegment("NTE", repeating: true),
                CreateSegment("OBR", required: true, choice: true),
                CreateSegment("RXO", required: true, choice: true),
                CreateSegment("DG1"));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "GROUP", "NTE", "OBR", "RXO", "DG1" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_ChoiceGroup_IncludesFirstChildrenOfChoiceGroupAndNextSibling()
        {
            // Arrange
            var nestedGroup = CreateGroup(
                "NESTED",
                CreateSegment("RXE", required: true),
                CreateSegment("RXR"));
            nestedGroup.IsRequired = true;
            nestedGroup.IsChoiceElement = true;

            var group = CreateGroup(
                "GROUP",
                CreateSegment("OBR", required: true, choice: true),
                nestedGroup,
                CreateSegment("NTE"));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "GROUP", "OBR", "NESTED", "RXE", "NTE" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_Segment_ReturnsSegmentName()
        {
            // Arrange
            var segment = CreateSegment("RXO", required: true, choice: true);

            // Act
            var result = segment.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "RXO" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_CalledTwice_ReturnsSameInstance()
        {
            // Arrange
            var group = CreateGroup("GROUP", CreateSegment("OBR", required: true));
            var initial = group.GetAllPossibleFirstChildren();

            // Act
            group.Children.Insert(0, CreateSegment("NTE"));
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.SameAs(initial).And.EquivalentTo(new[] { "GROUP", "OBR" }));
        }
        #endregion

        #region GetAllChildNames
        [Test]
        public void GetAllChildNames_NestedGroups_ReturnsEveryDescendantName()
        {
            // Arrange
            var tree = CreateMessageTree();

            // Act
            var result = tree["ROOT"].GetAllChildNames();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "MSH", "ORDER", "ORC", "OBR", "NTE" }));
        }

        [Test]
        public void GetAllChildNames_Segment_ReturnsEmptySet()
        {
            // Arrange
            var segment = CreateSegment("MSH");

            // Act
            var result = segment.GetAllChildNames();

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetAllChildNames_CalledTwice_ReturnsSameInstance()
        {
            // Arrange
            var group = CreateGroup("GROUP", CreateSegment("MSH"));
            var initial = group.GetAllChildNames();

            // Act
            group.Children.Add(CreateSegment("PID"));
            var result = group.GetAllChildNames();

            // Assert
            Assert.That(result, Is.SameAs(initial).And.EquivalentTo(new[] { "MSH" }));
        }
        #endregion

        #region GetNamesOfAllPossibleFollowingLeaves
        [Test]
        public void GetNamesOfAllPossibleFollowingLeaves_LeafInRepeatingGroup_IncludesFollowingLeavesAndGroupFirstChildren()
        {
            // Arrange
            var tree = CreateMessageTree();

            // Act
            var result = tree["OBR"].GetNamesOfAllPossibleFollowingLeaves();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "NTE", "ORDER", "ORC" }));
        }

        [Test]
        public void GetNamesOfAllPossibleFollowingLeaves_LastLeafOutsideRepeatingGroup_ReturnsEmptySet()
        {
            // Arrange
            var tree = CreateMessageTree();

            // Act
            var result = tree["NTE"].GetNamesOfAllPossibleFollowingLeaves();

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetNamesOfAllPossibleFollowingLeaves_CalledTwice_ReturnsSameInstance()
        {
            // Arrange
            var tree = CreateMessageTree();
            var initial = tree["OBR"].GetNamesOfAllPossibleFollowingLeaves();

            // Act
            tree["OBR"].NextLeaf = null;
            var result = tree["OBR"].GetNamesOfAllPossibleFollowingLeaves();

            // Assert
            Assert.That(result, Is.SameAs(initial).And.Contains("NTE"));
        }
        #endregion

        #region NextSibling
        [Test]
        public void NextSibling_NotLastChild_ReturnsNextChild()
        {
            // Arrange
            var first = CreateSegment("MSH");
            var second = CreateSegment("PID");
            CreateGroup("GROUP", first, second);

            // Act
            var result = first.NextSibling;

            // Assert
            Assert.That(result, Is.SameAs(second));
        }

        [Test]
        public void NextSibling_LastChild_ThrowsInvalidOperationException()
        {
            // Arrange
            var last = CreateSegment("PID");
            CreateGroup("GROUP", CreateSegment("MSH"), last);

            // Act & Assert
            Assert.That(() => last.NextSibling, Throws.InvalidOperationException);
        }

        [Test]
        public void NextSibling_NoParent_ThrowsInvalidOperationException()
        {
            // Arrange
            var segment = CreateSegment("MSH");

            // Act & Assert
            Assert.That(() => segment.NextSibling, Throws.InvalidOperationException);
        }

        [Test]
        public void NextSibling_CalledTwice_ReturnsCachedValue()
        {
            // Arrange
            var first = CreateSegment("MSH");
            var second = CreateSegment("PID");
            var group = CreateGroup("GROUP", first, second);
            var initial = first.NextSibling;

            // Act
            group.Children.Insert(1, CreateSegment("EVN"));
            var result = first.NextSibling;

            // Assert
            Assert.That(result, Is.SameAs(initial).And.SameAs(second));
        }
        #endregion

        #region FirstSibling
        [Test]
        public void FirstSibling_NoParent_ReturnsNull()
        {
            // Arrange
            var segment = CreateSegment("MSH");

            // Act
            var result = segment.FirstSibling;

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public void FirstSibling_FirstChild_ReturnsNull()
        {
            // Arrange
            var first = CreateSegment("MSH");
            CreateGroup("GROUP", first, CreateSegment("PID"));

            // Act
            var result = first.FirstSibling;

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public void FirstSibling_LaterChild_ReturnsParentsFirstChild()
        {
            // Arrange
            var first = CreateSegment("MSH");
            var last = CreateSegment("PV1");
            CreateGroup("GROUP", first, CreateSegment("PID"), last);

            // Act
            var result = last.FirstSibling;

            // Assert
            Assert.That(result, Is.SameAs(first));
        }

        [Test]
        public void FirstSibling_CalledTwice_ReturnsCachedValue()
        {
            // Arrange
            var first = CreateSegment("MSH");
            var second = CreateSegment("PID");
            CreateGroup("GROUP", first, second);
            var initial = second.FirstSibling;

            // Act
            second.Parent = null;
            var result = second.FirstSibling;

            // Assert
            Assert.That(result, Is.SameAs(initial).And.SameAs(first));
        }

        [Test]
        public void FirstSibling_FirstChildCalledTwice_ReturnsCachedNull()
        {
            // Arrange
            var first = CreateSegment("MSH");
            CreateGroup("GROUP", first, CreateSegment("PID"));
            var initial = first.FirstSibling;

            // Act
            first.Parent = CreateGroup("OTHER", CreateSegment("EVN"), CreateSegment("PV1"));
            var result = first.FirstSibling;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(initial, Is.Null);
                Assert.That(result, Is.Null);
            });
        }
        #endregion

        #region IsFinalChildOfParent
        [Test]
        public void IsFinalChildOfParent_NoParent_ReturnsTrue()
        {
            // Arrange
            var segment = CreateSegment("MSH");

            // Act
            var result = segment.IsFinalChildOfParent;

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public void IsFinalChildOfParent_LastChild_ReturnsTrue()
        {
            // Arrange
            var last = CreateSegment("PID");
            CreateGroup("GROUP", CreateSegment("MSH"), last);

            // Act
            var result = last.IsFinalChildOfParent;

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public void IsFinalChildOfParent_NotLastChild_ReturnsFalse()
        {
            // Arrange
            var first = CreateSegment("MSH");
            CreateGroup("GROUP", first, CreateSegment("PID"));

            // Act
            var result = first.IsFinalChildOfParent;

            // Assert
            Assert.That(result, Is.False);
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        public void IsFinalChildOfParent_CalledTwice_ReturnsCachedValue(int position, bool expected)
        {
            // Arrange
            var children = new[] { CreateSegment("MSH"), CreateSegment("PID") };
            var group = CreateGroup("GROUP", children);
            var initial = children[position].IsFinalChildOfParent;

            // Act
            group.Children.Add(CreateSegment("PV1"));
            var result = children[position].IsFinalChildOfParent;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(initial, Is.EqualTo(expected));
                Assert.That(result, Is.EqualTo(expected));
            });
        }
        #endregion

        #region Concurrency
        [TestCase("GetAllChildNames", "ROOT")]
        [TestCase("GetAllPossibleFirstChildren", "ROOT")]
        [TestCase("GetNamesOfAllPossibleFollowingLeaves", "OBR")]
        [TestCase("NextSibling", "MSH")]
        [TestCase("FirstSibling", "NTE")]
        [TestCase("FirstSibling", "MSH")]
        public void LazyMember_ReadConcurrentlyOnFreshDefinition_EveryThreadGetsSameInstance(
            string member, string definitionName)
        {
            // Arrange
            var definition = CreateMessageTree()[definitionName];
            Func<object> read = () => ReadMember(definition, member);

            // Act
            var results = RunConcurrently(read);
            var cached = read();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(results.Failures, Is.Empty);
                Assert.That(results.Values, Has.Count.EqualTo(ThreadCount));
                Assert.That(results.Values, Has.All.SameAs(cached));
            });
        }
        #endregion

#pragma warning disable SA1201
        private static StructureDefinition CreateSegment(
            string name, bool required = false, bool repeating = false, bool choice = false)
        {
            return new StructureDefinition
            {
                Name = name,
                NameAsItAppearsInParent = name,
                IsSegment = true,
                IsRequired = required,
                IsRepeating = repeating,
                IsChoiceElement = choice,
            };
        }

        private static StructureDefinition CreateGroup(string name, params StructureDefinition[] children)
        {
            var group = new StructureDefinition
            {
                Name = name,
                NameAsItAppearsInParent = name,
                IsSegment = false,
            };

            for (var i = 0; i < children.Length; i++)
            {
                children[i].Parent = group;
                children[i].Position = i;
                group.Children.Add(children[i]);
            }

            return group;
        }

        /// <summary>
        /// Builds ROOT(MSH, ORDER[repeating](ORC, OBR), NTE) with its leaves linked in order,
        /// and returns every definition in it by name.
        /// </summary>
        private static Dictionary<string, StructureDefinition> CreateMessageTree()
        {
            var msh = CreateSegment("MSH", required: true);
            var orc = CreateSegment("ORC", required: true);
            var obr = CreateSegment("OBR");
            var nte = CreateSegment("NTE");
            var order = CreateGroup("ORDER", orc, obr);
            order.IsRepeating = true;
            var root = CreateGroup("ROOT", msh, order, nte);

            msh.NextLeaf = orc;
            orc.NextLeaf = obr;
            obr.NextLeaf = nte;

            return new Dictionary<string, StructureDefinition>
            {
                { "ROOT", root },
                { "MSH", msh },
                { "ORDER", order },
                { "ORC", orc },
                { "OBR", obr },
                { "NTE", nte },
            };
        }

        private static object ReadMember(StructureDefinition definition, string member)
        {
            switch (member)
            {
                case nameof(StructureDefinition.GetAllChildNames):
                    return definition.GetAllChildNames();
                case nameof(StructureDefinition.GetAllPossibleFirstChildren):
                    return definition.GetAllPossibleFirstChildren();
                case nameof(StructureDefinition.GetNamesOfAllPossibleFollowingLeaves):
                    return definition.GetNamesOfAllPossibleFollowingLeaves();
                case nameof(StructureDefinition.NextSibling):
                    return definition.NextSibling;
                case nameof(StructureDefinition.FirstSibling):
                    return definition.FirstSibling;
                default:
                    throw new ArgumentOutOfRangeException(nameof(member), member, "Unknown member.");
            }
        }

        /// <summary>
        /// Starts every thread at the same moment and records each result or exception.
        /// </summary>
        private static ConcurrentResults<object> RunConcurrently(Func<object> action)
        {
            var results = new ConcurrentResults<object>();
            var threads = new List<Thread>();

            using (var barrier = new Barrier(ThreadCount))
            {
                for (var i = 0; i < ThreadCount; i++)
                {
                    var thread = new Thread(() =>
                    {
                        try
                        {
                            barrier.SignalAndWait();
                            results.AddValue(action());
                        }
                        catch (Exception ex)
                        {
                            results.AddFailure(ex);
                        }
                    });

                    thread.IsBackground = true;
                    threads.Add(thread);
                    thread.Start();
                }

                foreach (var thread in threads)
                {
                    if (!thread.Join(JoinTimeout))
                    {
                        results.AddFailure(new TimeoutException("A worker thread did not finish in time."));
                    }
                }
            }

            return results;
        }

        private sealed class ConcurrentResults<T>
        {
            private readonly object syncRoot = new object();

            public List<T> Values { get; } = new List<T>();

            public List<Exception> Failures { get; } = new List<Exception>();

            public void AddValue(T value)
            {
                lock (syncRoot)
                {
                    Values.Add(value);
                }
            }

            public void AddFailure(Exception exception)
            {
                lock (syncRoot)
                {
                    Failures.Add(exception);
                }
            }
        }
    }
}