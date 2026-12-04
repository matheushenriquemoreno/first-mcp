using EstoqueMoveis.McpServer.Configs;

// link lib: https://csharp.sdk.modelcontextprotocol.io/v2/concepts/index.html

// A flag própria do executável é removida antes de repassar os argumentos ao builder,
// para não ser interpretada como configuração do host.
var argumentos = args
    .Where(argumento => argumento is not "--http")
    .ToArray();

if (args.Contains("--http"))
{
    await ExecucaoServidorMcp.ExecutarHttpAsync(argumentos);
    return 0;
}

await ExecucaoServidorMcp.ExecutarStdioAsync(argumentos);
return 0;
