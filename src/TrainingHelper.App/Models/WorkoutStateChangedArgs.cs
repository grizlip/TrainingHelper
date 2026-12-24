namespace TrainingHelper.App.Models;

internal record struct WorkoutStateChangedArgs(int SecondsPassed, int TotalSeconds, int CurrentRound, bool Work, string ImagePath);
