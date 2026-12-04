using Core.PromptUser;
using Core.Sorter.Creator;
using Core.Sorter.MatchDetectors;
using Core.Sorter.Settings;
using Helper.FileSystem;
using Helpers.DataGathering;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using static Core.Sorter.Test.TestMatchDetectors;

namespace Core.Sorter.Executor
{
    /// <summary>
    /// Executes on all the rules made by SortAlgorithm
    /// </summary>
    public class RuleExecuter
    {
        private RuleEditor MyRuleEditor { get; set; }
        private Creator.PromptUser? MyPromptUser { get; set; }
        private JSONDataMinipulator<FileMoveInfo> MoveHistoryJSON;
        private GetSettingsTask MyGetSettingsTask;

        public RuleExecuter(Creator.PromptUser _promptUser, GetSettingsTask _MyGetSettingsTask)
        {
            MoveHistoryJSON = new JSONDataMinipulator<FileMoveInfo>("RuleExecutionHistory.json", "RuleExecutor");
            MyRuleEditor = new RuleEditor();
            AllRules = RuleEditor.GetRules();
            MyPromptUser = _promptUser;
            MyGetSettingsTask = _MyGetSettingsTask;
            //TEST DETECT RULE:
            /*if (MyPromptUser != null && MyPromptUser.UIEvent != null)
            {
                Debug.WriteLine($"EXECUTING PROMPT: |{MyPromptUser.UIEvent}|");
                MatchDetectors.Rule testRule = new MatchDetectors.Rule()
                {
                    Parameters = new()
                    {
                        new("")
                    },
                    StartPath = "",
                    EndPath = ""
                };
                FileInfo testInfo = new FileInfo("C:\\NonExistant");
                DetectExecuteRule(testRule, testInfo);
            }*/
        }

        public async Task DetectExecuteRule(MatchDetectors.Rule rule, FileInfo currentFileInfo, bool prompt = true)
        {
            if (prompt)
            {
                if(MyPromptUser == null)
                    throw new NoUserPrompterException();

                PromptData data = new PromptData()
                {
                    MyPromptReason = PromptData.PromptReason.RuleExecuted,
                    PromptString = $"Rule executed on folder: {currentFileInfo.DirectoryName}",
                    ParameterInfos = rule.Parameters.Select(
                        param => { return $"{param.FileProperty} contains: {param.PropertyContains}"; })
                        .ToString()!,
                    FileMoveInfos = null,
                    OldRules = AllRules,
                    StartPath = rule.StartPath,
                    EndPath = rule.EndPath
                };

                PromptResponse promptResult = await MyPromptUser.Prompt(data);

                if (promptResult.MyCode == PromptResponse.Code.UserOk || 
                    promptResult.MyCode == PromptResponse.Code.Closed)
                {
                    await ExecuteRule(rule, currentFileInfo);
                }
            } else
            {
                await ExecuteRule(rule, currentFileInfo);
            }
        }

        private class NoUserPrompterException : Exception { }

        public async Task ExecuteRule(MatchDetectors.Rule rule, FileInfo currentFileInfo)
        {
            Debug.Assert(rule.ShouldMove(currentFileInfo));
            Debug.WriteLine("executing rule");

            string fileName = currentFileInfo.Name;
            string fullStartPath = Path.Combine(rule.StartPath, fileName);
            string fullEndPath = Path.Combine(rule.EndPath, fileName);

            if(!File.Exists(fullEndPath))
                await MoveFile(fullStartPath, fullEndPath);

            FileMoveInfo ExecutedMove = new()
            {
                OldPath = fullStartPath,
                NewPath = fullEndPath
            };

            MoveHistoryJSON.Set(ExecutedMove);
        }

        public async Task ExecuteRule(MatchDetectors.Rule rule, List<FileInfo> allFileInfos)
        {
            List<string> fileNames = allFileInfos.Select(file => file.Name).ToList();
            List<string> fullStartPaths = fileNames.Select(fileName => Path.Combine(rule.StartPath, fileName)).ToList();
            string fullEndPath = Path.Combine(rule.EndPath);

            await MoveFiles(fullStartPaths, fullEndPath);

            foreach (string fullStartPath in fullStartPaths) 
            {
                FileMoveInfo ExecutedMove = new()
                {
                    OldPath = fullStartPath,
                    NewPath = fullEndPath
                };

                MoveHistoryJSON.Set(ExecutedMove);
            }
        }

        public async Task MoveFile(string start, string end)
        {
            await Task.Run(() =>
            {
                FileSystemManager.Move(start, end);
            });
        }
        public async Task MoveFiles(List<string> start, string end)
        {
            _ = Task.Run(() =>
            {
                FileSystemManager.MoveList(start, end);
            });
        }

        public void UndoExecution(FileMoveInfo UndoMove)
        {
            if (!File.Exists(UndoMove.NewPath))
                throw new UndoFileNotFoundException();
            
            FileSystemManager.Move(UndoMove.NewPath, UndoMove.OldPath);
        }
        class UndoFileNotFoundException : FileNotFoundException { }

        public void UndoExecution(List<FileMoveInfo> UndoMoves)
        {
            foreach(FileMoveInfo MoveInfo in UndoMoves)
            {
                try
                {
                    UndoExecution(MoveInfo);
                }
                catch (UndoFileNotFoundException UndoException)
                {
                    _ = UndoException;
                }
            }
        }

        private static List<MatchDetectors.Rule> ShouldExecuteRules(
            List<MatchDetectors.Rule> allRules,
            string currentPath,
            FileInfo currentFileInfo)
        {
            List<MatchDetectors.Rule> ShouldExecute = new();
            for (int i = 0; i < allRules.Count; i++)
            {
                MatchDetectors.Rule rule = allRules[i];

                if(rule.ShouldMove(currentFileInfo))
                {
                    ShouldExecute.Add(rule);
                }
            }
            return ShouldExecute;
        }

        /// <summary>
        /// Checks a folders' contents for any file that complies with the rule.
        /// Executes on those files.
        /// </summary>
        /// <param name="rule">the rule to check</param>
        /// <param name="folder">the path of the folder to check</param>
        public async Task ExecuteRuleOnFolder(MatchDetectors.Rule rule, string folder, bool prompt = true)
        {
            const int fileLimit = 100;
            List<FileInfo> files = FileUtility.GetFileInfoOfFolder(folder, fileLimit);
            List<FileInfo> ExecuteOnRules = files.Where(file =>
            {
                return rule.ShouldMove(file);
            }).ToList();

            if (prompt)
            {
                PromptData MyPromptData = new()
                {
                    MyPromptReason = PromptData.PromptReason.RuleExecuted,
                    PromptString = "A rule is going to be executed on an entire folder",
                    ParameterInfos = string.Join("; ", rule.Parameters.Select(param => { return param.ToString(); })),
                    OldRules = null,
                    StartPath = rule.StartPath,
                    EndPath = rule.EndPath
                };

                if (MyPromptUser == null)
                    throw new NoUserPrompterException();

                PromptResponse promptResponse = await MyPromptUser.Prompt(MyPromptData);

                if(promptResponse.MyCode == PromptResponse.Code.UserNo) { return; }
            }
            
            await ExecuteRule(rule, ExecuteOnRules);
        }

        public async Task<MatchDetectors.Rule?> LoopThroughRules(List<MatchDetectors.Rule>? rules, FileInfo file, string? oldPath)
        {
            if(rules == null) return null;

            List<MatchDetectors.Rule> ExecuteRules = ShouldExecuteRules(rules, file.FullName, file);

            //issue, what if ExecuteRules.Count > 1
            foreach(MatchDetectors.Rule rule in ExecuteRules)
            {
                try
                {
                    Settings.Settings mySettings = MyGetSettingsTask(this, new());
                    await DetectExecuteRule(rule, file, !mySettings.ruleExecutedPromptsHalted);
                } 
                catch (NoUserPrompterException)
                {
                    Debug.WriteLine("There was no user prompter to prompt! Executing anyways.");
                    await ExecuteRule(rule, file);
                }
            }

            return ExecuteRules.FirstOrDefault();
        }

        public void OnFileMove(string NewFilePath, string OldFilePath)
        {
            Debug.WriteLine("file moved");
            Task.Run(async () =>
            {
                await SafeLoopThroughRules(AllRules, new(NewFilePath), OldFilePath);
            });
        }

        public async Task SafeLoopThroughRules(List<MatchDetectors.Rule>? rules, FileInfo file, string? oldPath)
        {
            if (!Cleaner.IsClean(file.FullName))
            {
                return;
            }

            TimeSpan timeout = TimeSpan.FromSeconds(3);
            while (!file.Exists)
            {
                TimeSpan wait = TimeSpan.FromMilliseconds(100);
                timeout -= wait;
                if (timeout <= TimeSpan.MinValue)
                {
                    throw new TimeoutException("waited too long for a file that supposedly moved");
                }
                await Task.Delay(wait);
            }

            Debug.WriteLine("I am looping the rules now...");

            MatchDetectors.Rule? ExecutedRule = await LoopThroughRules(rules, file, oldPath);
            Debug.WriteLine($"Rule was executed: |{ExecutedRule}|");
            if(ExecutedRule != null)
                await ExecuteRuleOnFolder(ExecutedRule, file.DirectoryName!, true);
        }

        public void OnFileCreated(string NewFilePath)
        {
            _ = SafeLoopThroughRules(AllRules, new(NewFilePath), null);
        }

        static List<MatchDetectors.Rule>? AllRules {get; set;}

        public async Task OnRuleMade(MatchDetectors.Rule rule)
        {
            AllRules = RuleEditor.GetRules();

            string startPath = rule.StartPath;
            string? startDirectory = Path.GetDirectoryName(startPath);

            if (startDirectory != null) {
                await ExecuteRuleOnFolder(rule, startDirectory);
            }

            MyRuleEditor.AddRule(rule);
        }
    }
}
