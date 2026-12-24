# Automotive.Net.AI.Forecasting

[All packages](README.md)

## Backtest

`static class` in `Automotive.Net.AI.Forecasting`

Rolling-origin evaluation: every fold trains only on data from before the period it predicts.

| Member | Description |
|---|---|
| `BacktestScore Run(IForecaster method, ReadOnlySpan<double> history, int horizon, int folds = 4, int season = 12)` |  |
| `ValueTuple<Forecast, IReadOnlyList<BacktestScore>> Best(ReadOnlySpan<double> history, int horizon, int season = 12, int folds = 4, IReadOnlyList<IForecaster> methods)` | Scores all methods and forecasts with the most accurate one. |

## BacktestScore

`record` in `Automotive.Net.AI.Forecasting`

Accuracy over all backtest folds.

| Member | Description |
|---|---|
| `new BacktestScore(string Method, double MeanAbsoluteError, double Wape, double Mase, double Bias, double Coverage)` | Accuracy over all backtest folds. |
| `string Method` |  |
| `double MeanAbsoluteError` |  |
| `double Wape` |  |
| `double Mase` | Error relative to a seasonal naive forecast. Below 1 is better than naive. |
| `double Bias` |  |
| `double Coverage` | Share of actual values inside the forecast interval. The target is 0.9. |

## Croston

`class` in `Automotive.Net.AI.Forecasting`

Croston's method with the Syntetos-Boylan correction, for spare parts that sell only now and then.

| Member | Description |
|---|---|
| `new Croston(double alpha = 0.1)` | Croston's method with the Syntetos-Boylan correction, for spare parts that sell only now and then. |
| `string Name` |  |
| `int MinimumHistory` |  |
| `Forecast Forecast(ReadOnlySpan<double> history, int horizon)` |  |

## Forecast

`record` in `Automotive.Net.AI.Forecasting`

Forecast with an interval that widens over the horizon.

| Member | Description |
|---|---|
| `new Forecast(string Method, double[] Values, double[] Lower, double[] Upper)` | Forecast with an interval that widens over the horizon. |
| `string Method` |  |
| `double[] Values` |  |
| `double[] Lower` |  |
| `double[] Upper` |  |

## HoltWinters

`class` in `Automotive.Net.AI.Forecasting`

Holt-Winters exponential smoothing with a damped trend. Smoothing factors are fitted by grid search on one-step errors.

| Member | Description |
|---|---|
| `new HoltWinters(int season = 12, bool multiplicative = false, double damping = 0.98)` | Holt-Winters exponential smoothing with a damped trend. Smoothing factors are fitted by grid search on one-step errors. |
| `string Name` |  |
| `int MinimumHistory` |  |
| `Forecast Forecast(ReadOnlySpan<double> history, int horizon)` |  |

## IForecaster

`interface` in `Automotive.Net.AI.Forecasting`

Fits a history and extrapolates it.

| Member | Description |
|---|---|
| `string Name` |  |
| `int MinimumHistory` | Smallest history the method can work with. |
| `Forecast Forecast(ReadOnlySpan<double> history, int horizon)` |  |

## SeasonalNaive

`class` in `Automotive.Net.AI.Forecasting`

Repeats the last season. The baseline every other method has to beat.

| Member | Description |
|---|---|
| `new SeasonalNaive(int season = 12)` | Repeats the last season. The baseline every other method has to beat. |
| `string Name` |  |
| `int MinimumHistory` |  |
| `Forecast Forecast(ReadOnlySpan<double> history, int horizon)` |  |
