using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// EditMode-набор проверяет демонстрационный журнал событий без зависимости от UI-сцены.
public class ShutterEventLogTests
{
    private GameObject gameObject;
    private ShutterEventLog eventLog;

    [SetUp]
    public void SetUp()
    {
        gameObject = new GameObject("EventLogTest");
        eventLog = gameObject.AddComponent<ShutterEventLog>();
    }

    [TearDown]
    public void TearDown()
    {
        if (gameObject != null)
            Object.DestroyImmediate(gameObject);
    }

    [Test]
    public void Add_AndGetText_ReturnAddedMessage()
    {
        eventLog.Add("Open request received");

        string text = eventLog.GetText();

        Assert.That(text, Does.Contain("Open request received"));
    }

    [Test]
    public void MaxEntries_LimitsLineCount()
    {
        eventLog.maxEntries = 2;

        eventLog.Add("First");
        eventLog.Add("Second");
        eventLog.Add("Third");

        string text = eventLog.GetText();

        Assert.That(text, Does.Not.Contain("First"));
        Assert.That(text, Does.Contain("Second"));
        Assert.That(text, Does.Contain("Third"));
        Assert.AreEqual(2, CountNonEmptyLines(text));
    }

    [Test]
    public void ClearLog_RemovesAllEntries()
    {
        eventLog.Add("Fault triggered");

        eventLog.ClearLog();

        Assert.IsEmpty(eventLog.GetText());
    }

    [Test]
    public void OldEntries_AreRemovedWhenMaxEntriesExceeded()
    {
        eventLog.maxEntries = 3;

        eventLog.Add("A");
        eventLog.Add("B");
        eventLog.Add("C");
        eventLog.Add("D");

        string text = eventLog.GetText();

        Assert.That(text, Does.Not.Contain("A"));
        Assert.That(text, Does.Contain("B"));
        Assert.That(text, Does.Contain("C"));
        Assert.That(text, Does.Contain("D"));
    }

    private int CountNonEmptyLines(string text)
    {
        return text.Split('\n').Length - 1;
    }
}
