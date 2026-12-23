#if UNITY_EDITOR
using LostInFolds.Player;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class DiegeticHealthModelTests
    {
        [Test]
        public void EvaluateStage_MapsOfficialFourStageBoundaries()
        {
            Assert.AreEqual(DiegeticHealthStage.Full, DiegeticHealthModel.EvaluateStage(1.00f));
            Assert.AreEqual(DiegeticHealthStage.Full, DiegeticHealthModel.EvaluateStage(0.76f));

            Assert.AreEqual(DiegeticHealthStage.Worn, DiegeticHealthModel.EvaluateStage(0.75f));
            Assert.AreEqual(DiegeticHealthStage.Worn, DiegeticHealthModel.EvaluateStage(0.51f));

            Assert.AreEqual(DiegeticHealthStage.Pale, DiegeticHealthModel.EvaluateStage(0.50f));
            Assert.AreEqual(DiegeticHealthStage.Pale, DiegeticHealthModel.EvaluateStage(0.26f));

            Assert.AreEqual(DiegeticHealthStage.Critical, DiegeticHealthModel.EvaluateStage(0.25f));
            Assert.AreEqual(DiegeticHealthStage.Critical, DiegeticHealthModel.EvaluateStage(0.01f));
        }

        [Test]
        public void Damage_ClampsAtZeroFiresOnDiedOnceAndIgnoresInvalidOrPostDeathDamage()
        {
            var model = new DiegeticHealthModel(maxHealth: 100f, regenDelay: 4f, regenDuration: 6f);
            int diedCount = 0;
            model.OnDied += () => diedCount++;

            model.Damage(0f);
            model.Damage(-10f);
            Assert.AreEqual(100f, model.CurrentHealth, 0.0001f);

            model.Damage(150f);
            Assert.AreEqual(0f, model.CurrentHealth, 0.0001f);
            Assert.IsFalse(model.IsAlive);
            Assert.AreEqual(1, diedCount);

            model.Damage(20f);
            Assert.AreEqual(0f, model.CurrentHealth, 0.0001f);
            Assert.AreEqual(1, diedCount);
        }

        [Test]
        public void Tick_DelaysRegenThenHealsLinearlyAndResetsDelayOnDamage()
        {
            var model = new DiegeticHealthModel(maxHealth: 100f, regenDelay: 4f, regenDuration: 10f);
            model.Damage(50f);

            model.Tick(3.5f);
            Assert.AreEqual(50f, model.CurrentHealth, 0.0001f);

            model.Damage(10f);
            Assert.AreEqual(40f, model.CurrentHealth, 0.0001f);

            model.Tick(3.9f);
            Assert.AreEqual(40f, model.CurrentHealth, 0.0001f);

            model.Tick(0.1f);
            Assert.Greater(model.CurrentHealth, 40f);

            model.Tick(10f);
            Assert.AreEqual(100f, model.CurrentHealth, 0.0001f);
        }

        [Test]
        public void ResetHealth_RestoresFullHealthAndFiresVisualEvent()
        {
            var model = new DiegeticHealthModel(maxHealth: 100f, regenDelay: 4f, regenDuration: 6f);
            model.Damage(60f);

            DiegeticHealthStage lastStage = DiegeticHealthStage.Critical;
            float lastNormalized = 0f;
            model.OnVisualStateChanged += (stage, normalized) =>
            {
                lastStage = stage;
                lastNormalized = normalized;
            };

            model.ResetHealth();

            Assert.AreEqual(100f, model.CurrentHealth, 0.0001f);
            Assert.AreEqual(DiegeticHealthStage.Full, lastStage);
            Assert.AreEqual(1f, lastNormalized, 0.0001f);
        }

        [Test]
        public void Configure_UpdatesMaxHealthForVillageUpgradeBonus()
        {
            var model = new DiegeticHealthModel(maxHealth: 100f, regenDelay: 4f, regenDuration: 6f);
            model.Damage(25f);

            model.Configure(maxHealth: 125f, regenDelay: 4f, regenDuration: 6f, resetCurrentHealth: true);

            Assert.AreEqual(125f, model.MaxHealth, 0.0001f);
            Assert.AreEqual(125f, model.CurrentHealth, 0.0001f);
            Assert.AreEqual(1f, model.NormalizedHealth, 0.0001f);
            Assert.AreEqual(DiegeticHealthStage.Full, model.CurrentStage);
        }
    }
}
#endif
