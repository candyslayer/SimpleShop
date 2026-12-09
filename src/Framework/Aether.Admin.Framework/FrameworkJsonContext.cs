using System.Text.Json.Serialization;
using Aether.Common.DTOs;
using Aether.Security.Models;

namespace Aether.Framework;

[JsonSerializable(typeof(IdentityState))]
[JsonSerializable(typeof(AuthorizationSnapshot))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(ApiResponse<string>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class FrameworkJsonContext : JsonSerializerContext;
