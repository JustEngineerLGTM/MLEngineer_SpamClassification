using Microsoft.Extensions.ML;
using MLEngineer.API.Models;
using Microsoft.ML.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Задаем схему для модели
SchemaDefinition.Create(typeof(ModelInput));
SchemaDefinition.Create(typeof(ModelOutput));

var modelPath = builder.Configuration["ModelPath"];
builder.Services.AddPredictionEnginePool<ModelInput, ModelOutput>()
    .FromFile(
        filePath: modelPath,
        watchForChanges: true
    );

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapPost("/predict", (ModelInput input, PredictionEnginePool<ModelInput, ModelOutput> pool) =>
{
    var output = pool.Predict(input);
    return Results.Ok(new { output.IsSpam, output.Score });
});

app.Run();