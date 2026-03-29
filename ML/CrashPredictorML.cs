using Microsoft.ML;
using Microsoft.ML.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CrashQuantLab.ML;

public class CrashPredictorML
{
    private readonly MLContext _mlContext;

    private ITransformer? _model;
    private PredictionEngine<ModelInput, ModelOutput>? _engine;

    private readonly List<double> _history = new();

    private const string MODEL_PATH = "crash_model.zip";

    public CrashPredictorML()
    {
        _mlContext = new MLContext();

        LoadModel();
    }

    public void AddCrash(double value)
    {
        _history.Add(value);

        if (_history.Count > 500)
            _history.RemoveAt(0);

        if (_history.Count % 30 == 0)
            TrainModel();
    }

    public bool CanPredict()
    {
        return _engine != null && _history.Count >= 5;
    }

    public double PredictNextCrash()
    {
        if (!CanPredict())
            return _history.Average();

        int n = _history.Count;

        var input = new ModelInput
        {
            Prev1 = (float)_history[n - 1],
            Prev2 = (float)_history[n - 2],
            Prev3 = (float)_history[n - 3],
            Prev4 = (float)_history[n - 4],
            Prev5 = (float)_history[n - 5]
        };

        var result = _engine!.Predict(input);

        double value = result.Score;

        if (value < 1)
            value = 1;

        if (value > 20)
            value = 20;

        return value;
    }

    private void TrainModel()
    {
        if (_history.Count < 50)
            return;

        var data = new List<ModelInput>();

        for (int i = 5; i < _history.Count; i++)
        {
            data.Add(new ModelInput
            {
                Prev1 = (float)_history[i - 1],
                Prev2 = (float)_history[i - 2],
                Prev3 = (float)_history[i - 3],
                Prev4 = (float)_history[i - 4],
                Prev5 = (float)_history[i - 5],
                Label = (float)_history[i]
            });
        }

        IDataView trainingData = _mlContext.Data.LoadFromEnumerable(data);

        var pipeline = _mlContext.Transforms
            .Concatenate("Features",
                nameof(ModelInput.Prev1),
                nameof(ModelInput.Prev2),
                nameof(ModelInput.Prev3),
                nameof(ModelInput.Prev4),
                nameof(ModelInput.Prev5))
            .Append(_mlContext.Regression.Trainers.FastTree());

        _model = pipeline.Fit(trainingData);

        _engine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(_model);

        SaveModel();
    }

    private void SaveModel()
    {
        try
        {
            if (_model == null)
                return;

            using var fs = new FileStream(MODEL_PATH, FileMode.Create);

            _mlContext.Model.Save(_model, null, fs);
        }
        catch
        {
        }
    }

    private void LoadModel()
    {
        try
        {
            if (!File.Exists(MODEL_PATH))
                return;

            using var fs = new FileStream(MODEL_PATH, FileMode.Open);

            _model = _mlContext.Model.Load(fs, out _);

            _engine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(_model);
        }
        catch
        {
        }
    }

    private class ModelInput
    {
        public float Prev1 { get; set; }
        public float Prev2 { get; set; }
        public float Prev3 { get; set; }
        public float Prev4 { get; set; }
        public float Prev5 { get; set; }

        public float Label { get; set; }
    }

    private class ModelOutput
    {
        [ColumnName("Score")]
        public float Score { get; set; }
    }
}