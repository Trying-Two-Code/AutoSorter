using Core.FileSystem;
using Core.PromptUser;
using Core.Sorter.Creator;
using Core.Sorter.Test;
using System;
using System.Collections.Generic;
using System.Text;
using Core.Sorter.Settings;

namespace Core;

public delegate Task<PromptResponse> UITask(object sender, PromptData args);
public delegate Settings GetSettingsTask(object sender, EventArgs args);
public delegate List<object> GetUserActionTask(object sender, EventArgs args);

public class CoreAlgorithm
{
    // Core entry point.
    // Holds and coordinates all core algorithms/subsystems.
    // AutoSorter is only one algorithm; future algorithms can be added here
    // without putting their implementation directly into this class.

    private readonly AutoSorter _autoSorter;
    private readonly SortAlgorithm _sortAlgorithm;
    private readonly TestAll AutoSorterTester;

    public CoreAlgorithm(String path, String sourceRoot, UITask _uIEvent, GetSettingsTask _getSettings)
    {
        Sorter.Creator.PromptUser _promptUser = new Sorter.Creator.PromptUser(_uIEvent);
        _autoSorter = new AutoSorter(path, sourceRoot, _promptUser, _getSettings);

        GetUserActionTask _getUserAction = _autoSorter.SendAllDataInstance.GetUserActions;

        _sortAlgorithm = new SortAlgorithm(sourceRoot, _promptUser, _getSettings, _getUserAction, _autoSorter._ruleExecuter);
        GetSettingsTask _myGetSettings = _getSettings;

        _autoSorter.SendAllDataInstance.OnFileMoveEvent += _sortAlgorithm.OnDataGained;
        AutoSorterTester = new TestAll(_uIEvent);
        Task.Run(() => { AutoSorterTester.Start(); });
    }

    public void Start()
    {
        _autoSorter.Start();
        _sortAlgorithm.Start();
    }

    public void Stop()
    {
        _autoSorter.Stop();
        _sortAlgorithm.Stop();
    }
}