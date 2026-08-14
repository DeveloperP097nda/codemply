using System.Text;
using System.Text.Json.Serialization;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Hubs;
using Codemply.Api.OpenApi;
using Codemply.Api.Options;
using Codemply.Api.Services;
using Codemply.Api.Services.Companion;
using Codemply.Api.Services.Conversations;
using Codemply.Api.Services.Llm;
using Codemply.Api.Services.Speech;
using Codemply.Api.Services.Tutoring;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicyName = "CodemplyWebApp";

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<MongoDbOptions>()
    .Bind(builder.Configuration.GetSection(MongoDbOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<StorageOptions>()
    .Bind(builder.Configuration.GetSection(StorageOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<LlmOptions>()
    .Bind(builder.Configuration.GetSection(LlmOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddDbContext<CodemplyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer")));

var storage = builder.Configuration.GetSection(StorageOptions.SectionName).Get<StorageOptions>()
              ?? new StorageOptions();

if (storage.ConversationStore == ConversationStoreProvider.MongoDb)
{
    BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

    builder.Services.AddSingleton<IMongoClient>(_ =>
    {
        var settings = MongoClientSettings.FromConnectionString(
            builder.Configuration.GetConnectionString("MongoDb"));

        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        settings.ConnectTimeout = TimeSpan.FromSeconds(5);

        return new MongoClient(settings);
    });

    builder.Services.AddScoped<MongoContext>();
}

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.Password.RequiredLength = 12;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<CodemplyDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                  ?? throw new InvalidOperationException("Jwt configuration section is missing.");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.Zero
        };

        options.MapInboundClaims = false;
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(token) &&
                    context.HttpContext.Request.Path.StartsWithSegments(TutorHub.Path))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },
        };
    })
    .AddScheme<CompanionAuthenticationOptions, CompanionAuthenticationHandler>(
        CompanionAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization();

builder.Services.AddScoped<ICompanionService, CompanionService>();
builder.Services.AddSingleton<IDiffRequestCoordinator, DiffRequestCoordinator>();
builder.Services.AddSingleton<IProjectCoordinator, ProjectCoordinator>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicyName, policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

builder.Services.AddDataProtection();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IApiKeyProtector, ApiKeyProtector>();
builder.Services.AddScoped<IApiKeyResolver, ApiKeyResolver>();

builder.Services.AddHttpClient(OpenAiCompatibleChatBackend.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromMinutes(3);
});

builder.Services.AddHttpClient(SpeechService.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromMinutes(1);
});

builder.Services.AddScoped<ISpeechService, SpeechService>();

builder.Services.AddSingleton<IChatBackend, AnthropicChatBackend>();
builder.Services.AddSingleton<IChatBackend, OpenAiCompatibleChatBackend>();
builder.Services.AddSingleton<ILlmClient, LlmClient>();
if (storage.ConversationStore == ConversationStoreProvider.MongoDb)
{
    builder.Services.AddScoped<IConversationStore, ConversationStore>();
    builder.Services.AddScoped<ILearnerMemoryStore, LearnerMemoryStore>();
    builder.Services.AddHostedService<MongoIndexInitializer>();
}
else
{
    builder.Services.AddScoped<IConversationStore, SqlConversationStore>();
    builder.Services.AddScoped<ILearnerMemoryStore, SqlLearnerMemoryStore>();
}

builder.Services.AddScoped<ITutorService, TutorService>();
builder.Services.AddSingleton<SummaryQueue>();
builder.Services.AddSingleton<ISummaryQueue>(services => services.GetRequiredService<SummaryQueue>());
builder.Services.AddHostedService<SummaryWorker>();

builder.Services.AddSingleton<CheatsheetQueue>();
builder.Services.AddHostedService<CheatsheetWorker>();

builder.Services.AddScoped<ITopicCompletion, TopicCompletion>();
builder.Services.AddScoped<IQuizService, QuizService>();
builder.Services.AddScoped<IChallengeService, ChallengeService>();
builder.Services.AddScoped<IProgressService, ProgressService>();

builder.Services.AddSignalR();

builder.Services.AddControllers()

    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerSecurityRequirementTransformer>();
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Codemply API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "Codemply API";
    });
}

app.UseCors(CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<TutorHub>(TutorHub.Path);
app.MapHub<CompanionHub>(CompanionHub.Path);

app.Run();
