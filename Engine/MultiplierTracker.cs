namespace CrashQuantLab.Engine;

public class MultiplierTracker
{
    private double _lastValue = 1;
    private DateTime _lastTime = DateTime.Now;

    private double _velocity = 0;

    public double Predict(double current)
    {
        var now = DateTime.Now;
        double dt = (now - _lastTime).TotalSeconds;

        if (dt <= 0 || dt > 0.5) // Se passar muito tempo, reseta o tempo
        {
            _lastTime = now;
            _lastValue = current;
            _velocity = 0;
            return current;
        }

        // Calcula velocidade atual (x por segundo)
        double instantVelocity = (current - _lastValue) / dt;
        
        // Filtra a velocidade para evitar saltos bruscos
        _velocity = (_velocity * 0.6) + (instantVelocity * 0.4);

        // Previsão para o próximo frame (aproximadamente 30ms à frente)
        double prediction = current + (_velocity * 0.03);

        _lastValue = current;
        _lastTime = now;

        // Limita a previsão para não subir mais que 5% por frame (segurança)
        return Math.Min(current * 1.05, prediction);
    }
}