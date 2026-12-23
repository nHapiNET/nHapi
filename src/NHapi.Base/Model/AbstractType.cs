/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "AbstractType.java".  Description:

  "An abstract Type that provides a default implementation of getName()"

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2001.  All Rights Reserved.

  Contributor(s): ______________________________________.

  Alternatively, the contents of this file may be used under the terms of the
  GNU General Public License (the "GPL"), in which case the provisions of the GPL are
  applicable instead of those above.  If you wish to allow use of your version of this
  file only under the terms of the GPL and not to allow others to use your version
  of this file under the MPL, indicate your decision by deleting  the provisions above
  and replace  them with the notice and other provisions required by the GPL License.
  If you do not delete the provisions above, a recipient may use your version of
  this file under either the MPL or the GPL.
*/

namespace NHapi.Base.Model
{
    using System.Collections;
    using System.Reflection;

    /// <summary> An abstract Type that provides a default implementation of getName().
    ///
    /// </summary>
    /// <author>  Bryan Tripp.
    /// </author>
    public class AbstractType : IType
    {
        // Short type names by runtime type, so TypeName doesn't take a Substring on every call.
        // The cache holds one entry per distinct AbstractType subclass for the lifetime of the
        // process. Types from dynamic or collectible assemblies aren't cached, so the cache doesn't
        // stop an assembly unloading. Hashtable is safe for any number of concurrent readers with
        // one writer at a time, on every target framework, so reads take no lock and writers
        // serialise on TypeNamesLock.
        private static readonly Hashtable TypeNames = new Hashtable();

        private static readonly object TypeNamesLock = new object();

        // Read by reflection because the builds can't reference them on every target. The net35
        // build has no Assembly.IsDynamic, but may run on CLR 4, which does. Neither build has
        // Assembly.IsCollectible, which exists from .NET Core 3.0. A missing property reads as false.
        private static readonly PropertyInfo IsDynamicProperty = typeof(Assembly).GetProperty("IsDynamic");

        private static readonly PropertyInfo IsCollectibleProperty = typeof(Assembly).GetProperty("IsCollectible");

        /// <summary> Creates a new instance of AbstractType.</summary>
        /// <param name="message">message to which this type belongs.
        /// </param>
        public AbstractType(IMessage message)
            : this(message, null)
        {
        }

        /// <summary> Creates a new instance of AbstractType.</summary>
        /// <param name="message">message to which this type belongs.
        /// <param name="description">The type description</param>
        /// </param>
        public AbstractType(IMessage message, string description)
        {
            ExtraComponents = new ExtraComponents(message);
            Description = description;
            Message = message;
        }

        /// <summary>
        /// Returns the name of the type (used in XML encoding and profile checking).
        /// </summary>
        public virtual string TypeName
        {
            get
            {
                var type = GetType();
                var name = (string)TypeNames[type];
                if (name == null)
                {
                    var longClassName = type.FullName;
                    name = longClassName.Substring(longClassName.LastIndexOf('.') + 1);
                    if (CanCacheName(type.Assembly))
                    {
                        lock (TypeNamesLock)
                        {
                            TypeNames[type] = name;
                        }
                    }
                }

                return name;
            }
        }

        /// <summary>
        /// Extra components.
        /// </summary>
        public virtual ExtraComponents ExtraComponents { get; }

        /// <returns> the message to which this Type belongs.
        /// </returns>
        public virtual IMessage Message { get; }

        /// <summary>
        /// Return the description of the type.
        /// </summary>
        public virtual string Description { get; }

        /// <summary>
        /// Whether names of types in an assembly may be cached without stopping it unloading.
        /// </summary>
        /// <param name="assembly">The assembly that defines the type.</param>
        /// <returns><see langword="false"/> for a dynamic or collectible assembly.</returns>
        internal static bool CanCacheName(Assembly assembly)
        {
            return !ReadFlag(IsDynamicProperty, assembly) && !ReadFlag(IsCollectibleProperty, assembly);
        }

        private static bool ReadFlag(PropertyInfo property, Assembly assembly)
        {
            return property != null && (bool)property.GetValue(assembly, null);
        }
    }
}