using App.Dados;
using VendaERP.Core;

var builder = WebApplication.CreateBuilder(args);


builder.Services.Configure<DBSettings>(builder.Configuration.GetSection("MongoConnection"));

builder.Services.AddSingleton<DBAccess>();

// Diário de obra: na memória com DADOS_DE_EXEMPLO=1 em desenvolvimento; senão, no banco.
// Na memória o DBAccess nem chega a ser criado.
if (builder.Environment.IsDevelopment()
    && Environment.GetEnvironmentVariable("DADOS_DE_EXEMPLO") == "1")
    builder.Services.AddSingleton<IDiario, DiarioMemoria>();
else
    builder.Services.AddSingleton<IDiario, DiarioMongo>();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Dashboard/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
