# API/Program.cs

## 1) Serve uploaded files (replace plain `app.UseStaticFiles();` or add before UseAuthentication)

```csharp
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // browser must trust the server's content-type, never "sniff" an upload as HTML/JS
        ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=31536000,immutable"; // names are unique GUIDs
    }
});
```

Order: `UseCors` ... `UseStaticFiles` can be before auth (images are public). Create folder `wwwroot` in the API project (or let LocalFileStorage create it).

## 2) Kestrel / IIS body limit (default 30 MB, ok for 8x5MB=40MB? NO -> raise)
The attributes on the controller already raise it for those 2 actions only. Nothing else to change.

## 3) .gitignore
```
wwwroot/uploads/
```

## 4) Docker
Mount a volume on `/app/wwwroot/uploads`, otherwise images disappear when the container is recreated.

## 5) Frontend image url
DB stores `/uploads/products/xxx.jpg` (relative). Angular `resolveImage()` already prefixes `environment.apiUrl`.
