using App.Ui.UiScripts;
using Core;
using Core.PromptUser;
using Core.Sorter.Creator;
using System.Windows;
using System.Windows.Input;
using Core.Sorter.Settings;
using System.Diagnostics;

namespace App.Ui.PromptUser.Visuals
{
    /// <summary>
    /// Interaction logic for RuleExecutedWindow.xaml
    /// </summary>
    public partial class RuleExecutedPromptWindow : Window
    {
        public EventHandler<Window> NewInfoWindowMade { get; set; }
        private PromptWindow MyPromptWindow;
        private PromptData MyPromptData;
        private Settings mySettings;

        public RuleExecutedPromptWindow(PromptData _promptData, Settings _settings)
        {
            InitializeComponent();
            MyPromptData = _promptData;
            mySettings = _settings;
            MyPromptWindow = new PromptWindow();
            MyPromptWindow.NewInfoInterfaceMade += NewInfoWindowMade;
        }

        public async Task<PromptResponse> GetUserInput()
        {
            return await MyPromptWindow.MyTaskResult.Task;
        }

        public void OnYesPressed(object sender, RoutedEventArgs e)
        {
            MyPromptWindow.DecisionMade(PromptResponse.ResponseOk);
            Close();
        }

        public void OnUndoClick(object sender, RoutedEventArgs e)
        {
            MyPromptWindow.DecisionMade(PromptResponse.ResponseUndo);
            Close();
        }

        public void OnRuleInfoClicked(object sender, RoutedEventArgs e)
        {
            List<InfoInterfaceItem> newRuleInformation = new()
            {
                new("")
                {
                    LabelText = $"Rule sends files from ({MyPromptData.StartPath}) to ({MyPromptData.EndPath})\n",
                },
                new("")
                {
                    LabelText = "Parameters: \n" + MyPromptData.ParameterInfos
                }
            };
            MyPromptWindow.CreateInformationInterface("Rule Executed", newRuleInformation);
        }
        
        public void OnHistoryClicked(object sender, RoutedEventArgs e)
        {
            List<InfoInterfaceItem> historyInformation = new()
            {
                new()
                {
                    LabelText = $"All automatic file movements: \n",
                }

            };
            if(MyPromptData.FileMoveHistory != null)
            {
                foreach (FileMoveInfo fileMove in MyPromptData.FileMoveHistory)
                {
                    historyInformation.Add(
                        new()
                        { 
                            LabelText = $"file moved from {fileMove.OldPath} to {fileMove.NewPath}"
                        }
                    );
                }
            }
            else
            {
                historyInformation.Add(new()
                {
                    LabelText = $"Is Empty."
                });
            }
            MyPromptWindow.CreateInformationInterface("File Movement History", historyInformation);
        }

        public void OnOtherRuleInfoClicked(object sender, RoutedEventArgs e)
        {
            List<InfoInterfaceItem> otherRuleItems = new();
            foreach (string ruleData in MyPromptData.OldRulesData) 
            { 
                otherRuleItems.Add(new InfoInterfaceItem() { LabelText = ruleData });
            }

            MyPromptWindow.CreateInformationInterface("Other Rules: ", otherRuleItems);
        }

        public void OnHaltNotificationsPressed(object? sender, InterfaceItemClickArgs e)
        {
            Debug.WriteLine("making my way through the matrix");
            if(e.DataElement != null)
            {
                System.Windows.Controls.ComboBox myComboBox = (System.Windows.Controls.ComboBox)e.DataElement;

                var SelectedItem = (System.Windows.Controls.ComboBoxItem)myComboBox.SelectedItem;
                if(SelectedItem == null)
                {
                    //User has not made a selection
                    return;
                }

                TimeSpan? SelectedItemDataContext = (TimeSpan)SelectedItem.Tag;

                if (SelectedItemDataContext != null)
                {
                    mySettings.haltRuleExecutedPromptsUntil = (DateTime)(DateTime.Now + SelectedItemDataContext);
                }
            }
            if(e.MuteUntil != null)
            {
                mySettings.haltRuleExecutedPromptsUntil = (DateTime)e.MuteUntil;
            }
        }

        public void OnSettingsClicked(object sender, RoutedEventArgs e)
        {
            List<InfoInterfaceItem> SettingsInterface = new()
            {
                new(){
                    LabelText = "sound muted: " + mySettings.muted.ToString(),
                },
                new(){
                    LabelText = "prompt ammount: " + mySettings.promptUserAmm.ToString(),
                },
                new(){
                    LabelText = "running: " + mySettings.running.ToString(),
                },
                new("MutePrompts")
                {
                    LabelText = "prompts muted: " + (mySettings.haltRuleExecutedPromptsUntil > DateTime.Now),
                    ClickHandler = OnHaltNotificationsPressed,
                    ChildContent = InfoInterfaceUserControls.MuteComboBox,
                    ButtonText = "mute prompts"
                }
            };
            MyPromptWindow.CreateInformationInterface("Settings", SettingsInterface);
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MyPromptWindow.DecisionMade(PromptResponse.ResponseClosed);
        }

        public void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }
    }
}
