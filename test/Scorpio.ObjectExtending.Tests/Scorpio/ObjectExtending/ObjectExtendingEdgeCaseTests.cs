using System;
using System.Collections.Generic;
using System.Linq;

using Scorpio.Data;

using Shouldly;

using Xunit;

namespace Scorpio.ObjectExtending
{
    public class ObjectExtendingEdgeCaseTests
    {
        private class MappingSource : IHasExtraProperties
        {
            public ExtraPropertyDictionary ExtraProperties { get; } = new ExtraPropertyDictionary();
        }

        private class MappingDestination : IHasExtraProperties
        {
            public ExtraPropertyDictionary ExtraProperties { get; } = new ExtraPropertyDictionary();
        }

        private class AnotherMappedType : IHasExtraProperties
        {
            public ExtraPropertyDictionary ExtraProperties { get; } = new ExtraPropertyDictionary();
        }

        [Fact]
        public void ExtraPropertyDictionary_CopyConstructor_CopiesEntriesIntoIndependentDictionary()
        {
            var original = new ExtraPropertyDictionary { ["name"] = "scorpio", ["count"] = 3 };

            var copy = new ExtraPropertyDictionary(original);
            original["name"] = "changed";
            original.Remove("count");

            copy.ShouldNotBeSameAs(original);
            copy["name"].ShouldBe("scorpio");
            copy["count"].ShouldBe(3);
        }

        [Fact]
        public void ExtraPropertyDictionary_CopyConstructor_RejectsNullDictionary()
        {
            var exception = Should.Throw<ArgumentNullException>(() => new ExtraPropertyDictionary(null));

            exception.ParamName.ShouldBe("dictionary");
        }

        [Fact]
        public void ObjectExtensionManager_ExposesConfigurationLookupsAndAnIndependentSnapshot()
        {
            var manager = new ObjectExtensionManager();
            var managerConfiguration = manager.Configuration;
            managerConfiguration["scope"] = "manager";

            manager.GetOrNull<MappingSource>().ShouldBeNull();
            manager.GetOrNull(typeof(MappingSource)).ShouldBeNull();
            manager.GetExtendedObjects().ShouldBeEmpty();

            manager.AddOrUpdate<MappingSource>(extension =>
            {
                extension.Configuration["scope"] = "extension";
                extension.AddOrUpdateProperty<string>("name", property => property.Configuration["scope"] = "property");
            });

            var extension = manager.GetOrNull<MappingSource>().ShouldNotBeNull();
            extension.ShouldBeSameAs(manager.GetOrNull(typeof(MappingSource)));
            extension.Configuration["scope"].ShouldBe("extension");
            extension.GetPropertyOrNull("name").ShouldNotBeNull().Configuration["scope"].ShouldBe("property");
            extension.GetPropertyOrNull("name").ShouldNotBeNull().ObjectExtension.ShouldBeSameAs(extension);
            managerConfiguration["scope"].ShouldBe("manager");

            var snapshot = manager.GetExtendedObjects();
            snapshot.ShouldBe(new[] { extension });
            manager.AddOrUpdate<AnotherMappedType>();
            snapshot.Count.ShouldBe(1);
            manager.GetExtendedObjects().Count.ShouldBe(2);
        }

        [Fact]
        public void ObjectExtensionInfo_RejectsNullType()
        {
            Should.Throw<ArgumentNullException>(() => new ObjectExtensionInfo(null)).ParamName.ShouldBe("type");
        }

        [Fact]
        public void ObjectExtensionPropertyInfo_RejectsNullConstructorArguments()
        {
            var extension = new ObjectExtensionInfo(typeof(MappingSource));

            Should.Throw<ArgumentNullException>(() => new ObjectExtensionPropertyInfo(null, typeof(string), "name"))
                .ParamName.ShouldBe("objectExtension");
            Should.Throw<ArgumentNullException>(() => new ObjectExtensionPropertyInfo(extension, null, "name"))
                .ParamName.ShouldBe("type");
            Should.Throw<ArgumentNullException>(() => new ObjectExtensionPropertyInfo(extension, typeof(string), null))
                .ParamName.ShouldBe("name");
        }

        [Fact]
        public void ObjectExtensionManager_AddOrUpdate_RejectsNullTypeArray()
        {
            var manager = new ObjectExtensionManager();

            Should.Throw<ArgumentNullException>(() => manager.AddOrUpdate((Type[])null))
                .ParamName.ShouldBe("types");
            Should.Throw<ArgumentNullException>(() => manager.AddOrUpdate((Type)null));
        }

        [Fact]
        public void ObjectExtensionInfo_AddOrUpdateProperty_UpdatesExistingDefinitionWithoutReordering()
        {
            var extension = new ObjectExtensionInfo(typeof(MappingSource));
            var callbacks = 0;

            extension.AddOrUpdateProperty<string>("zeta");
            extension.AddOrUpdateProperty<string>("alpha");
            extension.AddOrUpdateProperty<string>("zeta", property => callbacks++);

            callbacks.ShouldBe(1);
            extension.GetProperties().Select(property => property.Name).ShouldBe(new[] { "alpha", "zeta" });
            extension.HasProperty("zeta").ShouldBeTrue();
            extension.HasProperty("missing").ShouldBeFalse();
            extension.GetPropertyOrNull("missing").ShouldBeNull();
        }

        [Fact]
        public void Mapper_GenericObjectOverload_RejectsNullParticipants()
        {
            var destination = new MappingDestination();
            var source = new MappingSource();

            Should.Throw<ArgumentNullException>(() => ExtensibleObjectMapper.MapExtraPropertiesTo<MappingSource, MappingDestination>(null, destination))
                .ParamName.ShouldBe("source");
            Should.Throw<ArgumentNullException>(() => ExtensibleObjectMapper.MapExtraPropertiesTo(source, (MappingDestination)null))
                .ParamName.ShouldBe("destination");
        }

        [Fact]
        public void Mapper_ChecksRegisteredPairsAndSupportsAsymmetricOptionalDefinitions()
        {
            ObjectExtensionManager.Instance
                .AddOrUpdateProperty<MappingSource, string>("paired")
                .AddOrUpdateProperty<MappingSource, int>("sourceOptional", property => property.CheckPairDefinitionOnMapping = false)
                .AddOrUpdateProperty<MappingSource, int>("sourceRequired", property => property.CheckPairDefinitionOnMapping = true)
                .AddOrUpdateProperty<MappingDestination, string>("paired")
                .AddOrUpdateProperty<MappingDestination, int>("destinationOptional", property => property.CheckPairDefinitionOnMapping = false)
                .AddOrUpdateProperty<MappingDestination, int>("destinationRequired", property => property.CheckPairDefinitionOnMapping = true);

            ExtensibleObjectMapper.CanMapProperty<MappingSource, MappingDestination>("paired").ShouldBeTrue();
            ExtensibleObjectMapper.CanMapProperty<MappingSource, MappingDestination>("sourceOptional").ShouldBeTrue();
            ExtensibleObjectMapper.CanMapProperty<MappingSource, MappingDestination>("sourceRequired").ShouldBeFalse();
            ExtensibleObjectMapper.CanMapProperty<MappingSource, MappingDestination>("destinationOptional").ShouldBeTrue();
            ExtensibleObjectMapper.CanMapProperty<MappingSource, MappingDestination>("destinationRequired").ShouldBeFalse();
            ExtensibleObjectMapper.CanMapProperty<MappingSource, MappingDestination>("unregistered").ShouldBeFalse();
        }

        [Fact]
        public void Mapper_WithExplicitChecks_CopiesOnlyRegisteredPairsAndOverwritesCollidingValues()
        {
            ObjectExtensionManager.Instance
                .AddOrUpdateProperty<MappingSource, string>("paired")
                .AddOrUpdateProperty<MappingSource, int>("sourceOnly")
                .AddOrUpdateProperty<MappingDestination, string>("paired")
                .AddOrUpdateProperty<MappingDestination, int>("destinationOnly");

            var source = new MappingSource();
            source.ExtraProperties["paired"] = "from-source";
            source.ExtraProperties["sourceOnly"] = 42;
            source.ExtraProperties["transient"] = true;
            var destination = new MappingDestination();
            destination.ExtraProperties["paired"] = "stale";
            destination.ExtraProperties["destinationOnly"] = 7;
            destination.ExtraProperties["untouched"] = "keep";

            ExtensibleObjectMapper.MapExtraPropertiesTo(source, destination, MappingPropertyDefinitionChecks.Both);

            destination.ExtraProperties["paired"].ShouldBe("from-source");
            destination.ExtraProperties["destinationOnly"].ShouldBe(7);
            destination.ExtraProperties["untouched"].ShouldBe("keep");
            destination.HasProperty("sourceOnly").ShouldBeFalse();
            destination.HasProperty("transient").ShouldBeFalse();
        }

        [Fact]
        public void Mapper_ExplicitNone_IgnoresRegisteredPairingRulesAndSkipsIgnoredSourceEntries()
        {
            ObjectExtensionManager.Instance
                .AddOrUpdateProperty<MappingSource, string>("paired")
                .AddOrUpdateProperty<MappingDestination, string>("paired");

            var source = new ExtraPropertyDictionary
            {
                ["paired"] = "value",
                ["unregistered"] = 8,
                ["ignored"] = "skip"
            };
            var destination = new ExtraPropertyDictionary { ["kept"] = "old" };

            ExtensibleObjectMapper.MapExtraPropertiesTo<MappingSource, MappingDestination>(
                source,
                destination,
                MappingPropertyDefinitionChecks.None,
                new[] { "ignored" });

            destination["paired"].ShouldBe("value");
            destination["unregistered"].ShouldBe(8);
            destination["kept"].ShouldBe("old");
            destination.ContainsKey("ignored").ShouldBeFalse();
        }
    }
}
