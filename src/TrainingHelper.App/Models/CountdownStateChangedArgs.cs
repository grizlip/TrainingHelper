namespace TrainingHelper.App.Models;

internal record struct CountdownStateChangedArgs(int SecondsPassed, int TotalSeconds, int CurrentRound, bool Work, string ImagePath);