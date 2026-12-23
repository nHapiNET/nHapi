/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;

    /// <summary>
    /// Checks that looking primitive rules up through the scope index gives the same result as checking
    /// every binding in the list, however the list is edited.
    /// </summary>
    [TestFixture]
    public class PrimitiveRuleBindingListTests
    {
        private static readonly string[] Versions = { "2.3", "2.5", "2.5.1", "*", null };

        private static readonly string[] TypeNames = { "ST", "NM", "FT", "UNBOUND", "st", string.Empty, "*", null };

        #region Differential
        [Test]
        public void GetPrimitiveRules_GeneratedEdits_MatchesAPlainScan(
            [Range(1, 40)] int seed,
            [Values(false, true)] bool includeUnusualItems)
        {
            // Arrange
            var numbers = new Numbers(seed);
            var sut = new ValidationContextImpl();

            for (var step = 0; step < 150; step++)
            {
                // Act
                var edit = Edit((ArrayList)sut.PrimitiveRuleBindings, numbers, includeUnusualItems);

                // Assert
                AssertMatchesScan(sut, $"Seed {seed}, step {step}, after {edit}");
            }
        }
        #endregion

        #region Edits
        [Test]
        public void EveryVirtualMemberOfArrayList_IsOverriddenOrKnownNotToChangeTheItems()
        {
            // Arrange
            var readOnly = new[]
            {
                "get_Capacity", "set_Capacity", "get_Count", "get_IsFixedSize", "get_IsReadOnly",
                "get_IsSynchronized", "get_SyncRoot", "BinarySearch", "Clone", "Contains", "CopyTo",
                "GetEnumerator", "GetRange", "IndexOf", "LastIndexOf", "ToArray", "TrimToSize",
            };

            // Act
            var missed = typeof(PrimitiveRuleBindingList)
                .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(m => m.IsVirtual && m.DeclaringType == typeof(ArrayList) && !readOnly.Contains(m.Name))
                .Select(m => m.ToString());

            // Assert
            Assert.That(missed, Is.Empty);
        }

        [Test]
        public void GetPrimitiveRules_ListEditedThroughViewsAndWrappers_SeesEveryEdit()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var list = (ArrayList)sut.PrimitiveRuleBindings;
            var edits = new Action[]
            {
                () => ArrayList.Synchronized(list).Add(NewBinding("ST", 1)),
                () => ArrayList.Adapter(list).Insert(0, NewBinding("ST", 2)),
                () => list.GetRange(0, 1).Add(NewBinding("ST", 3)),
                () => list.GetRange(0, 2)[0] = NewBinding("NM", 4),
                () => list.GetRange(0, 3).Reverse(),
                () => list.GetRange(1, 2).Clear(),
                () => ((IList)list).Remove(list[0]),
            };

            foreach (var edit in edits)
            {
                sut.GetPrimitiveRules("2.5", "ST", null);

                // Act
                edit();

                // Assert
                AssertMatchesScan(sut, "After an edit through a view or wrapper");
            }
        }

        [Test]
        public void GetPrimitiveRules_EditThrowsPartWay_SeesTheItemsAsTheyAre()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var list = (ArrayList)sut.PrimitiveRuleBindings;
            var positions = new Dictionary<object, int>();
            for (var i = 0; i < 40; i++)
            {
                var binding = NewBinding(i % 2 == 0 ? "ST" : "NM", i);
                positions.Add(binding, 40 - i);
                list.Add(binding);
            }

            var comparisons = 0;
            var throwingComparer = new DelegateComparer((x, y) =>
                ++comparisons > 60 ? throw new InvalidOperationException() : positions[x].CompareTo(positions[y]));
            var edits = new Action[]
            {
                () => list.Sort(0, list.Count, throwingComparer),
                () => list.Sort(throwingComparer),
                () => list.SetRange(0, new ThrowingCollection(NewBinding("ST", 100))),
                () => list.InsertRange(1, new ThrowingCollection(NewBinding("ST", 101))),
            };

            foreach (var edit in edits)
            {
                comparisons = 0;
                sut.GetPrimitiveRules("2.5", "ST", null);

                // Act
                Assert.That(() => edit(), Throws.Exception);

                // Assert
                AssertMatchesScan(sut, "After an edit which threw");
            }
        }
        #endregion

        #region Order of edits and versions
        [Test]
        public void GetPrimitiveRules_LookupDuringAnEdit_DoesNotHideTheEdit()
        {
            // Arrange
            var edits = new Dictionary<string, Action<ArrayList, Action>>
            {
                ["AddRange"] = (l, lookup) => l.AddRange(new CallbackCollection(lookup, NewBinding("ST", 1))),
                ["InsertRange"] = (l, lookup) => l.InsertRange(0, new CallbackCollection(lookup, NewBinding("ST", 2))),
                ["SetRange"] = (l, lookup) => l.SetRange(0, new CallbackCollection(lookup, NewBinding("ST", 3))),
                ["Sort"] = (l, lookup) => l.Sort(ReverseOrder(l, lookup)),
                ["Sort with a range"] = (l, lookup) => l.Sort(0, l.Count, ReverseOrder(l, lookup)),
                ["Remove"] = (l, lookup) =>
                {
                    l.Insert(0, new CallbackItem(lookup));
                    l.Remove(l[0]);
                },
            };

            Assert.Multiple(() =>
            {
                foreach (var edit in edits)
                {
                    var sut = new ValidationContextImpl();
                    var list = (PrimitiveRuleBindingList)sut.PrimitiveRuleBindings;
                    list.Add(NewBinding("NM", 4));
                    list.Add(NewBinding("ST", 5));
                    list.Add(NewBinding("ST", 6));
                    var lookups = 0;

                    // Act
                    edit.Value(list, () =>
                    {
                        lookups++;
                        list.TryGetCandidates("ST", out _);
                    });

                    // Assert
                    Assert.That(lookups, Is.Positive, edit.Key);
                    Assert.That(list.TryGetCandidates("ST", out _), Is.True, edit.Key);
                    AssertMatchesScan(sut, edit.Key);
                }
            });
        }

        [Test]
        public void TryGetCandidates_ListEditedWhileTheIndexIsBuilt_IndexesItAgain()
        {
            // Arrange
            var replacement = NewBinding("ST", 2);
            var sut = new PrimitiveRuleBindingList(4) { NewBinding("ST", 1) };
            var source = new EditedOnReadList(sut, () => sut[0] = replacement);

            // Act
            sut.TryGetCandidates("ST", source, out var during);
            sut.TryGetCandidates("ST", out var after);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(during, Has.None.SameAs(replacement), "The edit must follow the read.");
                Assert.That(after, Is.EqualTo(new[] { replacement }));
            });
        }
        #endregion

        #region TryGetCandidates
        [Test]
        public void TryGetCandidates_DefaultRules_AreIndexed()
        {
            // Arrange
            var strict = (PrimitiveRuleBindingList)new StrictValidation().PrimitiveRuleBindings;
            var standard = (PrimitiveRuleBindingList)new DefaultValidation().PrimitiveRuleBindings;

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(standard.TryGetCandidates("ST", out var st), Is.True);
                Assert.That(st, Has.Count.EqualTo(1));
                Assert.That(strict.TryGetCandidates("NM", out var nm), Is.True);
                Assert.That(nm, Has.Count.EqualTo(1));
            });
        }

        [TestCaseSource(nameof(UnusualItems))]
        public void TryGetCandidates_ItemThatCannotBeIndexed_ReturnsFalseUntilItIsRemoved(object item)
        {
            // Arrange
            var sut = new PrimitiveRuleBindingList(4) { NewBinding("ST", 1), item };

            // Act
            var before = sut.TryGetCandidates("ST", out _);
            sut.RemoveAt(1);
            var after = sut.TryGetCandidates("ST", out _);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(before, Is.False);
                Assert.That(after, Is.True);
            });
        }

        [Test]
        public void TryGetCandidates_TypesNoBindingNames_ShareOneList()
        {
            // Arrange
            var sut = new PrimitiveRuleBindingList(4) { NewBinding("ST", 1), NewBinding("*", 2) };

            // Act
            sut.TryGetCandidates("FIRST", out var first);
            sut.TryGetCandidates("SECOND", out var second);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(first, Has.Count.EqualTo(1));
                Assert.That(second, Is.SameAs(first));
            });
        }
        #endregion

        #region GetPrimitiveRules
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(33)]
        [TestCase(64)]
        [TestCase(65)]
        [TestCase(130)]
        public void GetPrimitiveRules_ManyBindingsForOneType_MatchesAPlainScan(int count)
        {
            // Arrange
            var sut = new ValidationContextImpl();
            for (var i = 0; i < count; i++)
            {
                sut.PrimitiveRuleBindings.Add(NewBinding("ST", i));
                AssertMatchesScan(sut, $"With {i + 1} active");
            }

            // Act
            for (var i = 0; i < count - 1; i++)
            {
                ((RuleBinding)sut.PrimitiveRuleBindings[i]).Active = false;

                // Assert
                AssertMatchesScan(sut, $"With the first {i + 1} of {count} inactive");
            }
        }

        [Test]
        public void GetPrimitiveRules_PropertyOverridden_UsesTheListItReturns()
        {
            // Arrange
            var sut = new CustomListContext();
            var rule = new SizeRule(10);
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", rule));
            var before = sut.GetPrimitiveRules("2.5", "ST", null);

            // Act
            sut.PrimitiveRuleBindings.Clear();
            var after = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(before, Is.EqualTo(new IPrimitiveTypeRule[] { rule }));
                Assert.That(after, Is.Empty);
            });
        }

        [Test]
        public void GetPrimitiveRules_BindingEditsTheListDuringALookup_MatchesAPlainScan()
        {
            // Arrange
            var added = NewBinding("ST", 2);
            var sut = new ValidationContextImpl();
            var binding = new CallbackBinding(() =>
            {
                if (!sut.PrimitiveRuleBindings.Contains(added))
                {
                    sut.PrimitiveRuleBindings.Add(added);
                }
            });
            sut.PrimitiveRuleBindings.Add(binding);

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.That(rules, Is.EqualTo(new[] { binding.Rule, added.Rule }));
        }

        [Test]
        public void GetPrimitiveRules_ActiveChangedBetweenCalls_IsSeenWithoutAnEdit()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var binding = NewBinding("ST", 1);
            sut.PrimitiveRuleBindings.Add(binding);

            for (var i = 0; i < 4; i++)
            {
                // Act
                binding.Active = !binding.Active;

                // Assert
                Assert.That(sut.GetPrimitiveRules("2.5", "ST", null), Has.Length.EqualTo(binding.Active ? 1 : 0));
            }
        }

        [Test]
        public void GetPrimitiveRules_ListEditedWhileOtherThreadsRead_EveryEditIsSeenByLaterCalls()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var unseen = new List<int>();
            var stop = 0;
            var readers = Enumerable.Range(0, 4).Select(_ => new Thread(() =>
            {
                while (Volatile.Read(ref stop) == 0)
                {
                    try
                    {
                        sut.GetPrimitiveRules("2.5", "ST", null);
                    }
                    catch (Exception)
                    {
                        // ArrayList allows a reader to see a new count before the new item, on Arm for
                        // example, and a null item makes a lookup throw. Only later calls matter here.
                    }
                }
            }) { IsBackground = true }).ToList();
            readers.ForEach(r => r.Start());

            // Act
            for (var i = 1; i <= 2000; i++)
            {
                sut.PrimitiveRuleBindings.Add(NewBinding(i % 2 == 0 ? "NM" : "ST", i));
                if (sut.GetPrimitiveRules("2.5", "ST", null).Length != (i + 1) / 2)
                {
                    unseen.Add(i);
                }
            }

            Volatile.Write(ref stop, 1);
            var allJoined = readers.All(r => r.Join(TimeSpan.FromSeconds(30)));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(allJoined, Is.True, "A reader did not finish in time.");
                Assert.That(unseen, Is.Empty);
            });
        }
        #endregion

#pragma warning disable SA1201
        private static IEnumerable<TestCaseData> UnusualItems()
        {
            yield return new TestCaseData(null).SetArgDisplayNames("null");
            yield return new TestCaseData("text").SetArgDisplayNames("not a binding");
            yield return new TestCaseData(new RuleBinding(null, "ST", null)).SetArgDisplayNames("no version");
            yield return new TestCaseData(new RuleBinding("*", null, null)).SetArgDisplayNames("no scope");
            yield return new TestCaseData(new CallbackBinding(() => { })).SetArgDisplayNames("subclass");
        }

        private static RuleBinding NewBinding(string scope, int size) => new RuleBinding("*", scope, new SizeRule(size));

        private static int SizeOf(object item) =>
            ((item as RuleBinding)?.Rule as SizeRule)?.Description.Length ?? 0;

        private static void AssertMatchesScan(ValidationContextImpl sut, string message)
        {
            foreach (var version in Versions)
            {
                foreach (var typeName in TypeNames)
                {
                    var expected = Outcome(() => Scan(sut.PrimitiveRuleBindings, version, typeName));

                    // The second call uses the index the first one built.
                    var first = Outcome(() => sut.GetPrimitiveRules(version, typeName, null));
                    var second = Outcome(() => sut.GetPrimitiveRules(version, typeName, null));

                    if (!first.SequenceEqual(expected) || !second.SequenceEqual(expected))
                    {
                        Assert.Fail($"{message}: the rules for {typeName ?? "null"} in {version ?? "null"} differ.");
                    }
                }
            }
        }

        private static object[] Outcome(Func<IPrimitiveTypeRule[]> lookup)
        {
            try
            {
                return lookup();
            }
            catch (Exception ex)
            {
                return new object[] { ex.GetType(), ex.Message };
            }
        }

        // The lookup as it was before the list was indexed.
        private static IPrimitiveTypeRule[] Scan(IList bindings, string version, string typeName)
        {
            var active = new List<IRule>();
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i] as RuleBinding
                    ?? throw new InvalidCastException("Item in rule binding list is not a RuleBinding");
                if (binding.Active && binding.AppliesToVersion(version) && binding.AppliesToScope(typeName))
                {
                    active.Add(binding.Rule);
                }
            }

            return active
                .Select(r => r == null || r is IPrimitiveTypeRule ? (IPrimitiveTypeRule)r : throw new ArrayTypeMismatchException())
                .ToArray();
        }

        private static string Edit(ArrayList list, Numbers numbers, bool includeUnusualItems)
        {
            object NextItem() => numbers.NextItem(includeUnusualItems);
            object[] NextItems() => Enumerable.Range(0, numbers.Next(4)).Select(_ => NextItem()).ToArray();
            var count = list.Count;
            var start = numbers.Next(count + 1);
            var length = numbers.Next(count - start + 1);
            var comparer = new DelegateComparer((x, y) => SizeOf(x).CompareTo(SizeOf(y)));

            // Shorter lists reach more of the edge cases, so long ones are cut down.
            if (count > 25)
            {
                list.RemoveRange(start, length);
                return "RemoveRange on a long list";
            }

            switch (numbers.Next(20))
            {
                case 0:
                    list.Clear();
                    return "Clear";
                case 1:
                    list.AddRange(NextItems());
                    return "AddRange";
                case 2:
                    list.Insert(start, NextItem());
                    return "Insert";
                case 3:
                    list.InsertRange(start, NextItems());
                    return "InsertRange";
                case 4:
                    list.Reverse();
                    return "Reverse";
                case 5:
                    list.Reverse(start, length);
                    return "Reverse with a range";
                case 6:
                    list.Sort(comparer);
                    return "Sort";
                case 7:
                    list.Sort(start, length, comparer);
                    return "Sort with a range";
                case 8:
                    list.SetRange(start, Enumerable.Range(0, length).Select(_ => NextItem()).ToArray());
                    return "SetRange";
                case 9:
                    list.GetRange(start, length).Add(NextItem());
                    return "Add to a range";
                case 10:
                    list.TrimToSize();
                    return "TrimToSize";
                case 11 when count > 0:
                    list.RemoveAt(numbers.Next(count));
                    return "RemoveAt";
                case 12 when count > 0:
                    list.Remove(list[numbers.Next(count)]);
                    return "Remove";
                case 13 when count > 0:
                case 14 when count > 0:
                    list[numbers.Next(count)] = NextItem();
                    return "replacing an item";
                case 15 when count > 0:
                case 16 when count > 0:
                    if (list[numbers.Next(count)] is RuleBinding binding)
                    {
                        binding.Active = !binding.Active;
                    }

                    return "changing Active";
                default:
                    list.Add(NextItem());
                    return "Add";
            }
        }

        /// <summary>A fixed sequence of numbers for each seed, the same on every framework.</summary>
        private sealed class Numbers
        {
            private uint state;

            public Numbers(int seed) => state = ((uint)seed * 2654435761u) | 1u;

            public int Next(int limit)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (int)(state % (uint)limit);
            }

            public object NextItem(bool includeUnusualItems)
            {
                if (includeUnusualItems && Next(12) == 0)
                {
                    var unusual = UnusualItems().ToList();
                    return unusual[Next(unusual.Count)].Arguments[0];
                }

                var versions = new[] { "*", "*", "2.3", "2.5", "2.5.1" };
                var scopes = new[] { "ST", "ST", "NM", "FT", "*", string.Empty };
                IRule rule = new SizeRule((int)Math.Pow(10, Next(6)));
                if (Next(15) == 0)
                {
                    rule = Next(2) == 0 ? null : new NotAPrimitiveRule();
                }

                return new RuleBinding(versions[Next(versions.Length)], scopes[Next(scopes.Length)], rule)
                {
                    Active = Next(5) != 0,
                };
            }
        }

        private sealed class CustomListContext : ValidationContextImpl
        {
            public override IList PrimitiveRuleBindings { get; } = new List<RuleBinding>();
        }

        private sealed class CallbackBinding : RuleBinding
        {
            private readonly Action callback;

            public CallbackBinding(Action callback)
                : base("*", "ST", new SizeRule(1)) => this.callback = callback;

            public override bool AppliesToVersion(string theVersion)
            {
                callback();
                return base.AppliesToVersion(theVersion);
            }
        }

        private sealed class DelegateComparer : IComparer
        {
            private readonly Func<object, object, int> compare;

            public DelegateComparer(Func<object, object, int> compare) => this.compare = compare;

            public int Compare(object x, object y) => compare(x, y);
        }

        // Sorts the current items into the opposite order, with a lookup before each comparison.
        private static DelegateComparer ReverseOrder(ArrayList list, Action lookup)
        {
            var items = list.ToArray();
            return new DelegateComparer((x, y) =>
            {
                lookup();
                return Array.IndexOf(items, y).CompareTo(Array.IndexOf(items, x));
            });
        }

        private sealed class CallbackItem
        {
            private readonly Action callback;

            public CallbackItem(Action callback) => this.callback = callback;

            public override bool Equals(object obj)
            {
                callback();
                return ReferenceEquals(this, obj);
            }

            public override int GetHashCode() => 0;
        }

        private sealed class CallbackCollection : ICollection
        {
            private readonly Action callback;

            private readonly object[] items;

            public CallbackCollection(Action callback, params object[] items)
            {
                this.callback = callback;
                this.items = items;
            }

            public int Count => items.Length;

            public bool IsSynchronized => false;

            public object SyncRoot => this;

            public void CopyTo(Array array, int index)
            {
                callback();
                items.CopyTo(array, index);
            }

            public IEnumerator GetEnumerator() => items.GetEnumerator();
        }

        /// <summary>Reads another list, and edits it once straight after its first item is read.</summary>
        private sealed class EditedOnReadList : ArrayList
        {
            private readonly ArrayList list;

            private Action edit;

            public EditedOnReadList(ArrayList list, Action edit)
            {
                this.list = list;
                this.edit = edit;
            }

            public override int Count => list.Count;

            public override object this[int index]
            {
                get
                {
                    var item = list[index];
                    var pending = edit;
                    edit = null;
                    pending?.Invoke();
                    return item;
                }

                set
                {
                    list[index] = value;
                }
            }
        }

        private sealed class ThrowingCollection : ICollection
        {
            private readonly object first;

            public ThrowingCollection(object first) => this.first = first;

            public int Count => 2;

            public bool IsSynchronized => false;

            public object SyncRoot => this;

            public void CopyTo(Array array, int index)
            {
                array.SetValue(first, index);
                throw new InvalidOperationException();
            }

            public IEnumerator GetEnumerator() => throw new InvalidOperationException();
        }

        private sealed class NotAPrimitiveRule : IRule
        {
            public string Description => "not a primitive rule";

            public string SectionReference => null;
        }
#pragma warning restore SA1201
    }
}