using Core.PromptUser;
using Core.Sorter.Creator;
using Core.Sorter.MatchDetectors;
using System.Diagnostics;
using static Core.Sorter.Test.TestData;

namespace Core.Sorter.Test
{
    internal class TestPromptUser : ITestAutoSorter
    {
        public List<AutoSorterTestMethod> TestMethods { set; get; } = new();
        public UITask myUITask { get; init; }

        public TestPromptUser(UITask uiTask)
        {
            myUITask = uiTask;
            TestMethods.Add(TestCreatedPrompt);
            TestMethods.Add(TestExecutePrompt);
        }

        public bool TestsAllSucceed()
        {
            return !TestMethods.Any(method =>
            {
                return method() == false;
            });
        }

        bool TestCreatedPrompt()
        {
            PromptData nullData = PromptData.nullPrompt;

            PromptData TestTrueData = nullData.defaultPrompt;
            TestTrueData.MyPromptReason = PromptData.PromptReason.TestRuleCreated;
            TestTrueData.TestData = new TestData()
            {
                actions = new List<TestAction>()
                {
                    TestAction.ClickYes
                }
            };
            PromptResponse TestTrueDataResult = myUITask(this, TestTrueData).Result;
            bool TestTrueDataResultExpected = TestTrueDataResult.MyCode == PromptResponse.Code.UserOk;

            PromptData TestFalseData = nullData.defaultPrompt;
            TestFalseData.MyPromptReason = PromptData.PromptReason.TestRuleCreated;
            TestFalseData.TestData = new TestData()
            {
                actions = new List<TestAction>()
                {
                    TestAction.ClickNo
                }
            };
            PromptResponse TestFalseDataResult = myUITask(this, TestFalseData).Result;
            bool TestFalseDataResultExpected = TestFalseDataResult.MyCode == PromptResponse.Code.UserNo;

            return TestFalseDataResultExpected && TestTrueDataResultExpected;
        }

        bool TestExecutePrompt()
        {
            PromptData nullData = PromptData.nullPrompt;

            PromptData TestTrueData = nullData.defaultPrompt;
            TestTrueData.MyPromptReason = PromptData.PromptReason.TestRuleExecuted;
            TestTrueData.TestData = new TestData()
            {
                actions = new List<TestAction>()
                {
                    TestAction.ClickYes
                }
            };
            PromptResponse TestTrueDataResult = myUITask(this, TestTrueData).Result;
            bool TestTrueDataResultExpected = TestTrueDataResult.MyCode == PromptResponse.Code.UserOk;

            PromptData TestFalseData = nullData.defaultPrompt;
            TestFalseData.MyPromptReason = PromptData.PromptReason.TestRuleExecuted;
            TestFalseData.TestData = new TestData()
            {
                actions = new List<TestAction>()
                {
                    TestAction.ClickNo
                }
            };
            PromptResponse TestFalseDataResult = myUITask(this, TestFalseData).Result;
            bool TestFalseDataResultExpected = TestFalseDataResult.MyCode == PromptResponse.Code.UserUndo;

            return TestTrueDataResultExpected && TestFalseDataResultExpected;
        }
    }

    /// <summary>
    /// Holds data for testing.
    /// </summary>
    public class TestData()
    {
        public enum TestAction
        {
            ClickYes,
            ClickNo,
            ClickNewRuleInfo,
            ClickFileInfo,
            ClickOldRuleInfo,
            ClickSettings,
            CloseActiveWindow
        };

        public List<TestAction> actions = new List<TestAction>();
    }
}
