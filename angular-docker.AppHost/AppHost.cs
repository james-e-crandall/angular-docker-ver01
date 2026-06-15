using Microsoft.Extensions.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

// 1. A frontend service needed in both local and production
var frontend = builder
    .AddJavaScriptApp("my-website", "../my-website", runScriptName: "start")
    .WithHttpEndpoint(env: "PORT")
    .WithExternalHttpEndpoints();

// 2. ONLY FOR DEPLOYMENT: Add managed cloud infrastructure or conditional logging
if (builder.ExecutionContext.IsPublishMode)
{

    // OPTION A: If your Node app handles its own production web server (e.g., Express)
    // This builds the app into a container image for Azure Container Apps
    frontend.PublishAsDockerFile(); 

    #pragma warning disable ASPIREDOCKERFILEBUILDER001
    // Programmatically build the Angular production container
    var uidocker = builder.AddDockerfileBuilder("my-website-docker", "../my-website", context =>
    {
    // Stage 1: Build the Angular Application
        var buildStage = context.Builder.From("node:22-alpine", "build-env");
        
        buildStage.WorkDir("/app")
                .Copy("package*.json", "./")
                .Run("npm ci")
                .Copy(".", ".")
                .Run("npm run build -- --configuration=production");

        // Stage 2: Serve using Nginx
        var serveStage = context.Builder.From("nginx:alpine");
        
        // Copy the compiled static assets from the build stage into Nginx
        serveStage.CopyFrom("build-env", "/app/dist/my-website/browser", "/usr/share/nginx/html")
                .Expose(80);


        // context.Builder
        //     // Stage 1: Build the Angular application
        //     .From("node:20-alpine", "build")
        //     .WorkDir("/app")
        //     .Copy("package*.json", "./")
        //     .Run("npm ci")
        //     .Copy(".", ".")
        //     .Run("npm run build -- --configuration=production");
        
        // context.Builder
        //     // Stage 2: Serve using Nginx
        //     .From("nginx:alpine", "runtime")
        //     .Copy("build", "/app/dist/my-website/browser", "/usr/share/nginx/html")
        //     .Copy("nginx.conf", "/etc/nginx/conf.d/default.conf")
        //     .Expose(80);
    })
    .WithHttpEndpoint(targetPort: 80, name: "http");
    #pragma warning restore ASPIREDOCKERFILEBUILDER001
}

builder.Build().Run();
