using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WayOut.Tests.EditMode
{
    /// <summary>
    /// Logic tests for <see cref="ButtonIngameBase"/>: notification badge count/overflow/alert, lock and background sprite state,
    /// and the runtime click listener registered by <see cref="ButtonIngameBase.InitActionButton"/>.
    /// Fields are assigned through <see cref="SerializedObject"/>; notification punch is disabled so no tween starts.
    /// </summary>
    /// <remarks>Story type: UI logic. Location: Assets/Tests/EditMode/Editor/. Gate: BLOCKING.</remarks>
    [TestFixture]
    public class ButtonIngameBaseTests
    {
        private const int NotificationMax = 9;

        private GameObject _root;
        private GameObject _notification;
        private Button _button;
        private Image _background;
        private TMP_Text _notificationText;
        private Sprite _spriteOn;
        private Sprite _spriteOff;
        private Texture2D _texture;

        [SetUp]
        public void SetUp()
        {
            _texture = new Texture2D(2, 2);
            _spriteOn = Sprite.Create(_texture, new Rect(0f, 0f, 2f, 2f), Vector2.zero);
            _spriteOff = Sprite.Create(_texture, new Rect(0f, 0f, 2f, 2f), Vector2.zero);

            _notification = new GameObject("Notification", typeof(RectTransform));
            _notification.SetActive(false);
            var textGo = new GameObject("NotificationText", typeof(RectTransform));
            textGo.transform.SetParent(_notification.transform, false);
            _notificationText = textGo.AddComponent<TextMeshProUGUI>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            if (_notification != null) Object.DestroyImmediate(_notification);
            Object.DestroyImmediate(_spriteOn);
            Object.DestroyImmediate(_spriteOff);
            Object.DestroyImmediate(_texture);
        }

        private T CreateButton<T>() where T : ButtonIngameBase
        {
            _root = new GameObject("Button", typeof(RectTransform));
            _background = _root.AddComponent<Image>();
            _button = _root.AddComponent<Button>();
            var component = _root.AddComponent<T>();
            _notification.transform.SetParent(_root.transform, false);

            var serialized = new SerializedObject(component);
            serialized.FindProperty("button").objectReferenceValue = _button;
            serialized.FindProperty("imageBackground").objectReferenceValue = _background;
            serialized.FindProperty("rectTransform").objectReferenceValue = _root.transform;
            serialized.FindProperty("spriteOn").objectReferenceValue = _spriteOn;
            serialized.FindProperty("spriteOff").objectReferenceValue = _spriteOff;
            serialized.FindProperty("notification").objectReferenceValue = _notification;
            serialized.FindProperty("textNotification").objectReferenceValue = _notificationText;
            serialized.FindProperty("notificationMax").intValue = NotificationMax;
            serialized.FindProperty("notificationPunchScale").floatValue = 0f;
            serialized.FindProperty("playClickSfx").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        [Test]
        public void SetNotificationCount_AboveMax_ShowsOverflowText()
        {
            var sut = CreateButton<ButtonIngameBase>();

            sut.SetNotificationCount(NotificationMax + 6);

            Assert.IsTrue(sut.IsNotificationActive);
            Assert.AreEqual("9+", _notificationText.text);
        }

        [Test]
        public void SetNotificationCount_AtMax_ShowsExactCount()
        {
            var sut = CreateButton<ButtonIngameBase>();

            sut.SetNotificationCount(NotificationMax);

            Assert.AreEqual("9", _notificationText.text);
        }

        [Test]
        public void SetNotificationCount_WithinMax_ShowsCountAndActivates()
        {
            var sut = CreateButton<ButtonIngameBase>();

            sut.SetNotificationCount(3);

            Assert.IsTrue(sut.IsNotificationActive);
            Assert.IsTrue(_notificationText.gameObject.activeSelf);
            Assert.AreEqual("3", _notificationText.text);
        }

        [Test]
        public void SetNotificationCount_CountChangesWhileShown_UpdatesText()
        {
            var sut = CreateButton<ButtonIngameBase>();
            sut.SetNotificationCount(2);

            sut.SetNotificationCount(5);

            Assert.AreEqual("5", _notificationText.text);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void SetNotificationCount_ZeroOrLess_HidesNotification(int count)
        {
            var sut = CreateButton<ButtonIngameBase>();
            sut.SetNotificationCount(4);

            sut.SetNotificationCount(count);

            Assert.IsFalse(sut.IsNotificationActive);
        }

        [Test]
        public void SetNotificationCount_HiddenThenSameCount_RewritesText()
        {
            var sut = CreateButton<ButtonIngameBase>();
            sut.SetNotificationCount(4);
            sut.SetNotificationCount(0);
            _notificationText.SetText("stale");

            sut.SetNotificationCount(4);

            Assert.AreEqual("4", _notificationText.text);
        }

        [Test]
        public void SetNotificationAlert_NoAlertSprite_ShowsAlertText()
        {
            var sut = CreateButton<ButtonIngameBase>();

            sut.SetNotificationAlert(true);

            Assert.IsTrue(sut.IsNotificationActive);
            Assert.IsTrue(_notificationText.gameObject.activeSelf);
            Assert.AreEqual("!", _notificationText.text);
        }

        [Test]
        public void SetNotificationAlert_False_HidesNotification()
        {
            var sut = CreateButton<ButtonIngameBase>();
            sut.SetNotificationAlert(true);

            sut.SetNotificationAlert(false);

            Assert.IsFalse(sut.IsNotificationActive);
        }

        [Test]
        public void SetNotificationAlert_AfterCount_SwitchesToAlertText()
        {
            var sut = CreateButton<ButtonIngameBase>();
            sut.SetNotificationCount(7);

            sut.SetNotificationAlert(true);

            Assert.AreEqual("!", _notificationText.text);
        }

        [Test]
        public void SetLockState_True_MakesInteractableWithOnSprite()
        {
            var sut = CreateButton<ButtonIngameBase>();
            _button.interactable = false;

            sut.SetLockState(true);

            Assert.IsTrue(sut.IsInteractable);
            Assert.AreSame(_spriteOn, _background.sprite);
        }

        [Test]
        public void SetLockState_False_MakesNotInteractableWithOffSprite()
        {
            var sut = CreateButton<ButtonIngameBase>();

            sut.SetLockState(false);

            Assert.IsFalse(sut.IsInteractable);
            Assert.AreSame(_spriteOff, _background.sprite);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SetBackgroundSelected_Value_SwapsSprite(bool selected)
        {
            var sut = CreateButton<ButtonIngameBase>();

            sut.SetBackgroundSelected(selected);

            Assert.AreSame(selected ? _spriteOn : _spriteOff, _background.sprite);
        }

        [Test]
        public void InitActionButton_Click_InvokesActionOnce()
        {
            var sut = CreateButton<ButtonIngameBase>();
            int calls = 0;
            sut.InitActionButton(() => calls++);

            _button.onClick.Invoke();

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void InitActionButton_CalledTwice_InvokesOnlyLatestActionOnce()
        {
            var sut = CreateButton<ButtonIngameBase>();
            int first = 0;
            int second = 0;
            sut.InitActionButton(() => first++);
            sut.InitActionButton(() => second++);

            _button.onClick.Invoke();

            Assert.AreEqual(0, first);
            Assert.AreEqual(1, second);
        }

        [Test]
        public void InstantInitActionButton_Click_DoesNotInvokeAction()
        {
            var sut = CreateButton<ButtonIngameInstant>();
            int calls = 0;
            sut.InitActionButton(() => calls++);

            _button.onClick.Invoke();

            Assert.AreEqual(0, calls);
        }

        [Test]
        public void AddComponent_RequiredClickEffect_IsAdded()
        {
            CreateButton<ButtonIngameBase>();

            Assert.IsTrue(_root.TryGetComponent(out UIClickEffect _));
        }
    }
}
