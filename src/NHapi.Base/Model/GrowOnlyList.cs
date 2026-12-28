/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.Model
{
    using System;

    /// <summary>
    /// A list that is only ever added to. Items that exist are read without a lock, and it's safe to read
    /// while another thread adds.
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    internal sealed class GrowOnlyList<T>
        where T : class
    {
        private readonly object addLock = new object();

        private T[] items = new T[4];

        // Written after the item and the array that holds it, so a reader that sees the count sees both.
        private volatile int count;

        /// <summary>
        /// Gets the number of items.
        /// </summary>
        public int Count => count;

        /// <summary>
        /// Returns the item at the given index, creating it and all preceding items if necessary.
        /// </summary>
        /// <param name="index">The index, starting at 0.</param>
        /// <param name="message">The message the items belong to.</param>
        /// <param name="create">Creates an item for the message.</param>
        /// <returns>The item.</returns>
        public T GetOrAdd(int index, IMessage message, Func<IMessage, T> create)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (index >= count)
            {
                lock (addLock)
                {
                    while (count <= index)
                    {
                        if (count == items.Length)
                        {
                            var larger = new T[count * 2];
                            Array.Copy(items, larger, count);
                            items = larger;
                        }

                        items[count] = create(message);
                        count = count + 1;
                    }
                }
            }

            return items[index];
        }
    }
}