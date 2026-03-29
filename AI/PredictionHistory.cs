using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace CrashQuantLab.AI
{
    public class PredictionRecord
    {
        public DateTime Time { get; set; }
        public double Predicted { get; set; }
        public double Real { get; set; }
        public double Error => Math.Abs(Real - Predicted);
        public bool Hit => Predicted <= Real; // acertou se o crash foi maior que o alvo
    }

    public class PredictionHistory
    {
        private List<PredictionRecord> _records = new();
        private readonly string _file = "prediction_history.json";

        // =============================
        // ADD PALPITE
        // =============================
        public void AddPrediction(double predicted)
        {
            _records.Add(new PredictionRecord
            {
                Time = DateTime.Now,
                Predicted = predicted,
                Real = 0
            });

            Save();
        }

        // =============================
        // FINALIZA COM RESULTADO REAL
        // =============================
        public void ResolveLast(double real)
        {
            var last = _records.LastOrDefault(r => r.Real == 0);
            if (last == null) return;

            last.Real = real;

            Save();
        }

        // =============================
        // MÉTRICAS
        // =============================
        public double GetAccuracy()
        {
            var valid = _records.Where(r => r.Real > 0).ToList();
            if (valid.Count == 0) return 0;

            return valid.Count(r => r.Hit) / (double)valid.Count * 100.0;
        }

        public double GetAverageError()
        {
            var valid = _records.Where(r => r.Real > 0).ToList();
            if (valid.Count == 0) return 0;

            return valid.Average(r => r.Error);
        }

        public double GetBias()
        {
            var valid = _records.Where(r => r.Real > 0).ToList();
            if (valid.Count == 0) return 0;

            return valid.Average(r => r.Real - r.Predicted);
        }

        // =============================
        // AJUSTE AUTOMÁTICO
        // =============================
        public double AdjustPrediction(double predicted)
        {
            double bias = GetBias();

            // aplica correção inteligente
            double adjusted = predicted + bias;

            // limita
            if (adjusted < 1.0) adjusted = 1.0;
            if (adjusted > 100) adjusted = 100;

            return Math.Round(adjusted, 2);
        }

        // =============================
        // SAVE / LOAD
        // =============================
        public void Save()
        {
            try
            {
                File.WriteAllText(_file,
                    JsonSerializer.Serialize(_records, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(_file))
                {
                    File.WriteAllText(_file, "[]");
                }

                _records = JsonSerializer.Deserialize<List<PredictionRecord>>(
                    File.ReadAllText(_file)) ?? new();
            }
            catch
            {
                _records = new List<PredictionRecord>();
            }
        }

        // =============================
        // DEBUG INFO
        // =============================
        public string GetSummary()
        {
            return $"🎯 Accuracy: {GetAccuracy():F1}%\n" +
                   $"📉 Erro médio: {GetAverageError():F2}\n" +
                   $"⚖️ Bias: {GetBias():F2}\n" +
                   $"📊 Total: {_records.Count}";
        }
    }
}