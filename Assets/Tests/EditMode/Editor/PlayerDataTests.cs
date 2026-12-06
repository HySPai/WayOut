using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Tests the derived-value formulas in <see cref="PlayerData"/>.OnValidate and the integrity of every PlayerData asset in the project.
    /// gravityStrength = -(2 * jumpHeight) / jumpTimeToApex^2, jumpForce = |gravityStrength| * jumpTimeToApex,
    /// runAccelAmount = 50 * clamp(runAcceleration, 0.01, runMaxSpeed) / runMaxSpeed.
    /// </summary>
    /// <remarks>Story type: Logic. Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class PlayerDataTests
    {
        private const float Tolerance = 1e-4f;
        private const float AssetTolerance = 1e-3f;
        private const float PhysicsRate = 50f;
        private const float Sentinel = 123.456f;

        private static readonly MethodInfo OnValidateMethod =
            typeof(PlayerData).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);

        private PlayerData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<PlayerData>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_data != null) Object.DestroyImmediate(_data);
        }

        private void Validate()
        {
            Assert.IsNotNull(OnValidateMethod, "PlayerData.OnValidate was renamed or removed.");
            OnValidateMethod.Invoke(_data, null);
        }

        private void SetMovement(float jumpHeight, float timeToApex, float runMaxSpeed, float runAcceleration, float runDecceleration)
        {
            _data.jumpHeight = jumpHeight;
            _data.jumpTimeToApex = timeToApex;
            _data.runMaxSpeed = runMaxSpeed;
            _data.runAcceleration = runAcceleration;
            _data.runDecceleration = runDecceleration;
        }

        [Test]
        public void TypicalJump_ComputesGravityStrength()
        {
            SetMovement(4f, 0.5f, 10f, 5f, 5f);

            Validate();

            Assert.AreEqual(-32f, _data.gravityStrength, Tolerance);
        }

        [Test]
        public void TypicalJump_ComputesJumpForce()
        {
            SetMovement(4f, 0.5f, 10f, 5f, 5f);

            Validate();

            Assert.AreEqual(16f, _data.jumpForce, Tolerance);
        }

        [Test]
        public void TypicalJump_GravityScaleIsStrengthOverProjectGravity()
        {
            Assume.That(Physics2D.gravity.y, Is.Not.EqualTo(0f), "Project 2D gravity is zero; gravityScale is undefined.");
            SetMovement(4f, 0.5f, 10f, 5f, 5f);

            Validate();

            Assert.AreEqual(-32f / Physics2D.gravity.y, _data.gravityScale, Tolerance);
        }

        [TestCase(3.5f, 0.3f)]
        [TestCase(10f, 1.1f)]
        [TestCase(1f, 2f)]
        public void AnyJump_JumpForceEqualsTwoHeightOverTime(float height, float timeToApex)
        {
            SetMovement(height, timeToApex, 10f, 5f, 5f);

            Validate();

            Assert.AreEqual(2f * height / timeToApex, _data.jumpForce, Tolerance);
        }

        [Test]
        public void ZeroJumpHeight_ProducesZeroGravityAndForce()
        {
            SetMovement(0f, 0.5f, 10f, 5f, 5f);

            Validate();

            Assert.AreEqual(0f, _data.gravityStrength, Tolerance);
            Assert.AreEqual(0f, _data.jumpForce, Tolerance);
        }

        [Test]
        public void TinyTimeToApex_StaysFinite()
        {
            SetMovement(100f, 0.001f, 10f, 5f, 5f);

            Validate();

            Assert.IsFalse(float.IsInfinity(_data.gravityStrength) || float.IsNaN(_data.gravityStrength));
            Assert.IsFalse(float.IsInfinity(_data.jumpForce) || float.IsNaN(_data.jumpForce));
        }

        [Test]
        public void RunAcceleration_ComputesAccelAmount()
        {
            SetMovement(4f, 0.5f, 10f, 5f, 5f);

            Validate();

            Assert.AreEqual(PhysicsRate * 5f / 10f, _data.runAccelAmount, Tolerance);
            Assert.AreEqual(PhysicsRate * 5f / 10f, _data.runDeccelAmount, Tolerance);
        }

        [Test]
        public void RunAccelerationAboveMaxSpeed_ClampsToMaxSpeed()
        {
            SetMovement(4f, 0.5f, 10f, 20f, 30f);

            Validate();

            Assert.AreEqual(10f, _data.runAcceleration, Tolerance);
            Assert.AreEqual(10f, _data.runDecceleration, Tolerance);
            Assert.AreEqual(PhysicsRate, _data.runAccelAmount, Tolerance);
            Assert.AreEqual(PhysicsRate, _data.runDeccelAmount, Tolerance);
        }

        [Test]
        public void ZeroRunAcceleration_ClampsToMinimum()
        {
            SetMovement(4f, 0.5f, 10f, 0f, -1f);

            Validate();

            Assert.AreEqual(0.01f, _data.runAcceleration, Tolerance);
            Assert.AreEqual(0.01f, _data.runDecceleration, Tolerance);
            Assert.AreEqual(PhysicsRate * 0.01f / 10f, _data.runAccelAmount, Tolerance);
        }

        [TestCase(0f, 10f)]
        [TestCase(-0.5f, 10f)]
        [TestCase(0.5f, 0f)]
        [TestCase(0.5f, -3f)]
        public void NonPositiveTimeOrSpeed_LeavesDerivedValuesUntouched(float timeToApex, float runMaxSpeed)
        {
            SetMovement(4f, timeToApex, runMaxSpeed, 5f, 5f);
            _data.gravityStrength = Sentinel;
            _data.gravityScale = Sentinel;
            _data.jumpForce = Sentinel;
            _data.runAccelAmount = Sentinel;

            Validate();

            Assert.AreEqual(Sentinel, _data.gravityStrength);
            Assert.AreEqual(Sentinel, _data.gravityScale);
            Assert.AreEqual(Sentinel, _data.jumpForce);
            Assert.AreEqual(Sentinel, _data.runAccelAmount);
            Assert.AreEqual(5f, _data.runAcceleration);
        }

        private static List<PlayerData> LoadAllPlayerDataAssets()
        {
            List<PlayerData> result = new List<PlayerData>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(PlayerData), new[] { "Assets/_Game" }))
            {
                PlayerData asset = AssetDatabase.LoadAssetAtPath<PlayerData>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
            return result;
        }

        [Test]
        public void ProjectAssets_AtLeastOneExists()
        {
            Assert.IsNotEmpty(LoadAllPlayerDataAssets(), "No PlayerData asset found under Assets/_Game.");
        }

        [Test]
        public void ProjectAssets_HavePositiveJumpAndRunInputs()
        {
            List<string> failures = new List<string>();
            foreach (PlayerData asset in LoadAllPlayerDataAssets())
            {
                string path = AssetDatabase.GetAssetPath(asset);
                if (asset.jumpHeight <= 0f) failures.Add($"{path}: jumpHeight={asset.jumpHeight}");
                if (asset.jumpTimeToApex <= 0f) failures.Add($"{path}: jumpTimeToApex={asset.jumpTimeToApex}");
                if (asset.runMaxSpeed <= 0f) failures.Add($"{path}: runMaxSpeed={asset.runMaxSpeed}");
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void ProjectAssets_DerivedValuesMatchFormula()
        {
            List<string> failures = new List<string>();
            foreach (PlayerData asset in LoadAllPlayerDataAssets())
            {
                if (asset.jumpTimeToApex <= 0f || asset.runMaxSpeed <= 0f) continue;
                string path = AssetDatabase.GetAssetPath(asset);
                float expectedGravity = -(2f * asset.jumpHeight) / (asset.jumpTimeToApex * asset.jumpTimeToApex);
                float expectedForce = Mathf.Abs(expectedGravity) * asset.jumpTimeToApex;
                float expectedAccel = PhysicsRate * asset.runAcceleration / asset.runMaxSpeed;
                if (Mathf.Abs(asset.gravityStrength - expectedGravity) > AssetTolerance)
                    failures.Add($"{path}: gravityStrength={asset.gravityStrength}, expected {expectedGravity}");
                if (Mathf.Abs(asset.jumpForce - expectedForce) > AssetTolerance)
                    failures.Add($"{path}: jumpForce={asset.jumpForce}, expected {expectedForce}");
                if (Mathf.Abs(asset.runAccelAmount - expectedAccel) > AssetTolerance)
                    failures.Add($"{path}: runAccelAmount={asset.runAccelAmount}, expected {expectedAccel}");
            }

            Assert.IsEmpty(failures, "Stale derived values; reselect the asset in the Inspector to rerun OnValidate.\n" + string.Join("\n", failures));
        }
    }
}
