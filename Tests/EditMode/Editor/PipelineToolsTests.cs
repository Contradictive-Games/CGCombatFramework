using System.IO;
using System.Linq;
using CG.CombatFramework.Editor;
using NUnit.Framework;
using UnityEditor;

namespace CG.CombatFramework.Tests
{
    public sealed class PipelineToolsTests
    {
        private const string k_Folder = "Assets/CGPipelineToolsTests";
        private const string k_Old = @"%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 83d7349536655d54faad1f2d4ad4e472, type: 3}
  m_Name: Old
  m_EditorClassIdentifier: CG.CombatFramework::CG.CombatFramework.DamagePipeline
  Steps:
  - rid: 101
  - rid: 102
  - rid: 103
  references:
    version: 2
    RefIds:
    - rid: 101
      type: {class: ImmuneWithTagStep, ns: CG.CombatFramework, asm: CG.CombatFramework}
      data:
        tag: {fileID: 0}
    - rid: 102
      type: {class: CritStrikeStep, ns: CG.CombatFramework, asm: CG.CombatFramework}
      data:
        critChanceStat: {fileID: 0}
        critDamageStat: {fileID: 11400000, guid: STAT, type: 2}
        defaultCritDamage: 2.25
        noCritTag: {fileID: 0}
    - rid: 103
      type: {class: FlatReductionStep, ns: CG.CombatFramework, asm: CG.CombatFramework}
      data:
        reduction: {fileID: 0}
        ignorePeriodic: 0
";

        private TestAssets assets;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            if(!AssetDatabase.IsValidFolder(k_Folder)) AssetDatabase.CreateFolder("Assets", "CGPipelineToolsTests");
        }

        [TearDown]
        public void TearDown()
        {
            assets.Dispose();
            AssetDatabase.DeleteAsset(k_Folder);
        }

        [Test]
        public void OldDamagePipelineAssets_KeepTheirStepsAndValues()
        {
            var stat = UnityEngine.ScriptableObject.CreateInstance<StatType>();
            AssetDatabase.CreateAsset(stat, $"{k_Folder}/Stat.asset");
            string path = $"{k_Folder}/Old.asset";
            File.WriteAllText(path, k_Old.Replace("STAT", AssetDatabase.AssetPathToGUID($"{k_Folder}/Stat.asset")));
            AssetDatabase.ImportAsset(path);

            var pipeline = AssetDatabase.LoadAssetAtPath<HealthPipeline>(path);
            Assert.IsNotNull(pipeline);
            Assert.AreEqual(new[] { typeof(ImmuneWithTagStep), typeof(CritStrikeStep), typeof(FlatReductionStep) }, pipeline.DamageSteps.Select(s => s.GetType()).ToArray());
            Assert.AreEqual(0, pipeline.HealSteps.Length);
            using var serialized = new SerializedObject(pipeline);
            var crit = serialized.FindProperty("DamageSteps").GetArrayElementAtIndex(1);
            Assert.AreSame(stat, crit.FindPropertyRelative("critMultiplierStat").objectReferenceValue);
            Assert.AreEqual(2.25f, crit.FindPropertyRelative("defaultMultiplier").floatValue);
            Assert.IsFalse(crit.FindPropertyRelative("ignorePeriodic").boolValue, "old pipelines keep critting damage over time");
            Assert.IsFalse(serialized.FindProperty("DamageSteps").GetArrayElementAtIndex(2).FindPropertyRelative("ignorePeriodic").boolValue);
        }

        [Test]
        public void SharedSteps_AreOfferedInBothLists()
        {
            foreach(var type in new[] { typeof(CritStrikeStep), typeof(ImmuneWithTagStep), typeof(FlatReductionStep), typeof(StatMultiplierStep) })
            {
                CollectionAssert.Contains(BlockTypes.Candidates(typeof(IDamageStep)), type);
                CollectionAssert.Contains(BlockTypes.Candidates(typeof(IHealStep)), type);
                Assert.AreEqual(BlockCategory.PipelineStep, BlockCategories.Of(type));
            }
            CollectionAssert.DoesNotContain(BlockTypes.Candidates(typeof(IHealStep)), typeof(ArmorStep));
            CollectionAssert.DoesNotContain(BlockTypes.Candidates(typeof(IDamageStep)), typeof(HealAbsorbStep));
        }

        [Test]
        public void Tester_RunsTheListForItsMode()
        {
            var healthType = assets.Make<ResourceType>("Health");
            var received = assets.Stat("Received");
            var settings = new TesterSettings
            {
                Amount = 40f,
                StartHealth = 0.25f,
                Attacker = new SandboxSetup(),
                Defender = new SandboxSetup
                {
                    Stats = new[] { new StatValue { Stat = received, Value = 0.5f } },
                    Resources = new[] { new ResourceValue { Resource = healthType, Current = 100f } }
                }
            };
            var steps = new object[] { TestRecipes.Configure(new StatMultiplierStep(), ("targetStat", received)) };
            var order = new[] { 0 };
            using var simulation = new PipelineSimulation();

            settings.Mode = TesterMode.Heal;
            simulation.Load(settings);
            var heal = simulation.Trace(steps, order, new int[0], new TesterRandom(RollMode.AlwaysFail, 1));
            Assert.AreEqual(20f, heal.Final, 0.001f);
            Assert.AreEqual(25f, heal.HealthBefore, 0.001f);
            Assert.AreEqual(45f, heal.HealthAfter, 0.001f);

            settings.Mode = TesterMode.Damage;
            simulation.Load(settings);
            var damage = simulation.Trace(steps, order, new int[0], new TesterRandom(RollMode.AlwaysFail, 1));
            Assert.AreEqual(20f, damage.Final, 0.001f);
            Assert.AreEqual(80f, damage.HealthAfter, 0.001f);
        }

        [Test]
        public void EffectTimeline_HealsTheHost_ThroughHealAbsorb()
        {
            var pipeline = assets.Make<HealthPipeline>();
            pipeline.HealSteps = new IHealStep[] { new HealAbsorbStep() };
            var wound = assets.Effect("Wound", duration: 5f, behaviors: TestRecipes.Configure(new HealAbsorbBehavior(), ("amount", new ScalableValue(25f))));
            var report = new EffectSimulator().Run(new EffectLabSettings { Effect = wound, Duration = 4.5f, Pipeline = pipeline, HealEvery = 1f, HealAmount = 10f, IncomingEvery = 0.5f, IncomingDamage = 10f });
            Assert.AreEqual(15f, report.Healed, 0.01f);
            Assert.AreEqual(3f, report.EndedAt, 0.05f);
            Assert.AreEqual("Expired", report.EndReason);
            Assert.IsTrue(report.Events.Any(e => e.Text.Contains("10 absorbed")));
        }

        [Test]
        public void EffectTimeline_AppliesDamageModifiers()
        {
            var pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new StatusModifierStep() };
            var mark = assets.Effect("Mark", duration: 5f, behaviors: TestRecipes.Configure(new DamageModifierBehavior(), ("multiplier", 1.5f), ("against", ModifierAgainst.Applier)));
            var report = new EffectSimulator().Run(new EffectLabSettings { Effect = mark, Duration = 2.5f, Pipeline = pipeline, IncomingEvery = 1f, IncomingDamage = 10f });
            Assert.AreEqual(30f, report.DamageTaken, 0.01f);
        }

        [Test]
        public void EffectTimeline_SavesTheHostFromDeath()
        {
            var pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new DeathSaveStep() };
            var health = assets.Make<ResourceType>("Health");
            var save = assets.Effect("Save", duration: 0f, behaviors: TestRecipes.Configure(new DeathSaveBehavior(), ("healTo", 0.5f), ("cooldown", 1.5f)));
            var settings = new EffectLabSettings
            {
                Effect = save, Duration = 1.5f, Pipeline = pipeline, IncomingEvery = 1f, IncomingDamage = 500f,
                Host = new SandboxSetup { Resources = new[] { new ResourceValue { Resource = health, Current = 100f } } }
            };
            var saved = new EffectSimulator().Run(settings);
            Assert.IsFalse(saved.HostDied);
            Assert.AreEqual(50f, saved.Health[saved.Health.Count - 1].y, 0.01f);
            settings.Duration = 2.5f;
            Assert.IsTrue(new EffectSimulator().Run(settings).HostDied);
        }

        [Test]
        public void Doctor_WarnsWhenDeathSaveIsNotLast()
        {
            var pipeline = UnityEngine.ScriptableObject.CreateInstance<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new DeathSaveStep(), new ArmorStep() };
            AssetDatabase.CreateAsset(pipeline, $"{k_Folder}/Early.asset");
            Assert.IsTrue(Findings("pipeline-order").Contains(pipeline));
        }

        [Test]
        public void AbilityLab_ReportsAbilitiesBlockedByATag()
        {
            var stunned = assets.Tag("Stunned");
            var ability = assets.Make<AbilityDefinition>();
            ability.BlockedBy = new[] { stunned };
            using var simulator = new AbilitySimulator();
            var settings = new FireLabSettings { Ability = ability, Duration = 1f, Attacker = new SandboxSetup { Tags = new[] { stunned } } };
            var report = simulator.Run(settings, ability);
            Assert.AreEqual(0, report.Shots.Count);
            Assert.IsTrue(report.Waiting.ContainsKey(FireBlockReason.Blocked));
            settings.Attacker.Tags = System.Array.Empty<CombatTag>();
            Assert.Greater(simulator.Run(settings, ability).Shots.Count, 0);
        }

        [Test]
        public void Doctor_FindsPipelinesWithoutTheStepAnEffectNeeds()
        {
            var mark = UnityEngine.ScriptableObject.CreateInstance<StatusEffectDefinition>();
            mark.Behaviors = new IStatusEffectBehavior[] { new DamageModifierBehavior(), new HealAbsorbBehavior(), new DeathSaveBehavior() };
            AssetDatabase.CreateAsset(mark, $"{k_Folder}/Mark.asset");
            var bare = UnityEngine.ScriptableObject.CreateInstance<HealthPipeline>();
            AssetDatabase.CreateAsset(bare, $"{k_Folder}/Bare.asset");
            var full = UnityEngine.ScriptableObject.CreateInstance<HealthPipeline>();
            StudioTemplates.Pipelines[0].Build(full);
            AssetDatabase.CreateAsset(full, $"{k_Folder}/Full.asset");

            foreach(var id in new[] { "status-modifiers", "heal-absorb", "death-saves" })
            {
                var found = Findings(id);
                Assert.IsTrue(found.Contains(bare), id);
                Assert.IsFalse(found.Contains(full), id);
            }
        }

        [Test]
        public void Doctor_FindsPipelinesWithoutTheStepAnEmpoweredAttackNeeds()
        {
            var empower = UnityEngine.ScriptableObject.CreateInstance<StatusEffectDefinition>();
            StudioTemplates.Effects.First(t => t.Name == "Empowered Attack").Build(empower);
            AssetDatabase.CreateAsset(empower, $"{k_Folder}/Empower.asset");
            var bare = UnityEngine.ScriptableObject.CreateInstance<HealthPipeline>();
            AssetDatabase.CreateAsset(bare, $"{k_Folder}/Bare.asset");
            Assert.IsTrue(Findings("status-modifiers").Contains(bare));
        }

        private static System.Collections.Generic.List<UnityEngine.Object> Findings(string ruleId)
        {
            var found = new System.Collections.Generic.List<Finding>();
            DoctorRules.All.First(r => r.Id == ruleId).Check(new DoctorScan(null), found);
            return found.Select(f => f.Asset).ToList();
        }

        [Test]
        public void StandardTemplate_FillsBothLists()
        {
            var pipeline = assets.Make<HealthPipeline>();
            StudioTemplates.Pipelines[0].Build(pipeline);
            Assert.AreEqual(12, pipeline.DamageSteps.Length);
            Assert.IsInstanceOf<DeathSaveStep>(pipeline.DamageSteps[11]);
            Assert.IsTrue(pipeline.HealSteps.Any(s => s is HealAbsorbStep));
        }
    }
}
