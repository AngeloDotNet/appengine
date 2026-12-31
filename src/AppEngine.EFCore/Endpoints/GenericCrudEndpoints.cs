namespace AppEngine.EFCore.Endpoints;

// Dentro AppEngine il nome Results indica il namespace AppEngine.Results: l'alias torna alla classe di ASP.NET Core
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>
/// Provides helper methods for mapping conventional CRUD endpoints for an entity type.
/// </summary>
public static class GenericCrudEndpoints
{
    /// <summary>
    /// Maps a standard set of CRUD endpoints for the specified entity and DTO types.
    /// </summary>
    /// <typeparam name="TEntity">The entity type handled by the endpoints.</typeparam>
    /// <typeparam name="TKey">The entity identifier type.</typeparam>
    /// <typeparam name="TReadDto">The DTO type returned by read operations.</typeparam>
    /// <typeparam name="TCreateDto">The DTO type accepted by create operations.</typeparam>
    /// <typeparam name="TUpdateDto">The DTO type accepted by update operations.</typeparam>
    /// <typeparam name="TDbContext">The database context that contains the entity.</typeparam>
    /// <param name="app">The endpoint route builder used to register the routes.</param>
    /// <param name="routePrefix">The route prefix for the generated endpoint group.</param>
    /// <param name="tags">The tag assigned to the endpoint group for API metadata.</param>
    /// <param name="validationGroupName">The base name used to generate endpoint names.</param>
    /// <param name="idSelector">A function that selects the entity identifier.</param>
    /// <param name="toReadDto">A function that converts an entity to its read DTO representation.</param>
    /// <param name="toEntityFromCreate">A function that converts a create DTO into a new entity instance.</param>
    /// <param name="applyUpdate">A function that applies an update DTO to an existing entity instance.</param>
    /// <returns>The created <see cref="RouteGroupBuilder"/> containing the mapped CRUD endpoints.</returns>
    /// <exception cref="InvalidOperationException"><typeparamref name="TDbContext"/> is not registered, or <typeparamref name="TEntity"/> does not have
    /// a single primary key of type <typeparamref name="TKey"/> in its model.</exception>
    /// <remarks>
    /// The generated endpoints include:
    /// <list type="bullet">
    /// <item><description><c>GET /?pageNumber=1&amp;pageSize=20</c> to retrieve a page of entities ordered by key, within the limits of <see cref="PagingOptions"/>.</description></item>
    /// <item><description><c>GET /{id}</c> to retrieve a single entity by identifier.</description></item>
    /// <item><description><c>POST /</c> to create a new entity.</description></item>
    /// <item><description><c>PUT /{id}</c> to update an existing entity.</description></item>
    /// <item><description><c>DELETE /{id}</c> to delete an existing entity.</description></item>
    /// </list>
    /// Entities that implement <see cref="ISoftDelete"/> and are logically deleted are never returned, updated or deleted.
    /// The create and update DTOs are validated as <c>WithValidation</c> of <c>AppEngine.Validations</c> does.
    /// No authorization and no ownership filter is applied. Tenant isolation applies only when the context uses <c>ApplyTenantQueryFilter</c>
    /// and <see cref="TenantSaveChangesInterceptor{TTenantId}"/>; a write without a tenant or for another tenant is answered with <c>403</c>.
    /// When the model declares a concurrency token, <c>GET /{id}</c>, <c>POST /</c> and <c>PUT /{id}</c> return a strong <c>ETag</c>.
    /// <c>PUT</c> and <c>DELETE</c> answer <c>412</c> when <c>If-Match</c> does not match it, and <c>409</c> when the entity changes while it is being saved.
    /// Without <c>If-Match</c> the version read by the client is not checked.
    /// A duplicate key or unique index value is answered with <c>409</c> and the key <c>ERROR_{ENTITY}_ALREADY_EXISTS</c>;
    /// it is recognized on PostgreSQL, SQL Server and SQLite. Other database errors are not handled. When the provider batches commands, a duplicate of another entity saved together gets the same answer.
    /// A key whose text is empty, <c>.</c>, <c>..</c> or contains <c>/</c> is rejected by <c>POST /</c> with <c>422</c>, because <c>/{id}</c> could not address it.
    /// Only the tokens declared on the entity itself count: those of owned or complex types produce no <c>ETag</c>.
    /// The entity must have a single primary key of type <typeparamref name="TKey"/>. To check this, <typeparamref name="TDbContext"/> is resolved
    /// from a new scope while the routes are mapped.
    /// </remarks>
    public static RouteGroupBuilder MapCrudEndpoints<TEntity, TKey, TReadDto, TCreateDto, TUpdateDto, TDbContext>(this IEndpointRouteBuilder app, string routePrefix,
        string tags, string validationGroupName, Func<TEntity, TKey> idSelector, Func<TEntity, TReadDto> toReadDto, Func<TCreateDto, TEntity> toEntityFromCreate,
        Action<TEntity, TUpdateDto> applyUpdate) where TEntity : class where TKey : notnull where TCreateDto : class where TUpdateDto : class
        where TDbContext : DbContext
    {
        EnsureSingleKey<TEntity, TKey, TDbContext>(app.ServiceProvider);

        var entityName = typeof(TEntity).Name;
        var alreadyExistsKey = $"ERROR_{JsonNamingPolicy.SnakeCaseUpper.ConvertName(entityName)}_ALREADY_EXISTS";
        var group = app.MapGroup(routePrefix).WithTags(tags);

        // Get page
        // Il DbContext si risolve dai servizi: un parametro di tipo generico qui manda in errore l'analizzatore ASP.NET (AD0001)
        group.MapGet("/", async (int? pageNumber, int? pageSize, IOptions<PagingOptions> paging, HttpContext http) =>
        {
            var db = http.RequestServices.GetRequiredService<TDbContext>();
            var ct = http.RequestAborted;
            var options = paging.Value;
            var page = pageNumber ?? 1;
            var size = pageSize ?? options.DefaultPageSize;

            if (!options.IsValid(page, size))
            {
                return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid paging parameters",
                    detail: $"pageNumber starts from 1 and pageSize must be between 1 and {options.MaxPageSize}.");
            }

            var query = QueryActive<TEntity>(db);
            var totalCount = await query.CountAsync(ct);

            // L'ordinamento per chiave rende stabili le pagine
            var keyName = db.Model.FindEntityType(typeof(TEntity))!.FindPrimaryKey()!.Properties[0].Name;
            var items = await query.OrderBy(entity => EF.Property<TKey>(entity, keyName))
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync(ct);

            return Results.Ok(new PaginatedList<TReadDto>([.. items.Select(toReadDto)], totalCount, page, size));
        })
        .Produces<PaginatedList<TReadDto>>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithName($"{validationGroupName}_GetAll")
        .WithDescription($"Gets a page of {entityName} entities.")
        .WithSummary($"Gets a page of {entityName} entities.");

        // Get by id
        // I gestori con parametri di tipo generico passano come variabili Delegate: scritti direttamente in Map* mandano in errore l'analizzatore ASP.NET (AD0001)
        Delegate handler1 = async (TKey id, TDbContext db, HttpContext http, CancellationToken ct) =>
        {
            var item = await FindActiveAsync<TEntity, TKey>(db, id, ct);

            if (item is null)
            {
                return Results.NotFound();
            }

            SetETag(http.Response, GetETag(db, item));

            return Results.Ok(toReadDto(item));
        };
        group.MapGet("/{id}", handler1)
        .Produces<TReadDto>()
        .Produces(StatusCodes.Status404NotFound)
        .WithName($"{validationGroupName}_GetById")
        .WithDescription($"Gets a {entityName} entity by its ID.")
        .WithSummary($"Gets a {entityName} entity by its ID.");

        // Create
        Delegate handler2 = async ([FromBody] TCreateDto dto, TDbContext db, HttpContext http, CancellationToken ct) =>
        {
            var entity = toEntityFromCreate(dto);
            db.Set<TEntity>().Add(entity);

            // Dopo Add la chiave comprende quella di un value generator; il valore predefinito la lascia generare al database.
            // Una chiave così non si potrebbe più leggere, modificare né cancellare: la rotta /{id} non decodifica %2F,
            // una chiave vuota coincide con la raccolta e "." e ".." vengono risolti come segmenti del percorso
            var key = idSelector(entity);

            if (!EqualityComparer<TKey>.Default.Equals(key, default) && FormatKey(key) is var text
                && (text is "" or "." or ".." || text.Contains('/')))
            {
                return KeyNotAllowed(http, db.Model.FindEntityType(typeof(TEntity))!.FindPrimaryKey()!.Properties[0].Name);
            }

            if (await SaveAsync<TEntity>(db, alreadyExistsKey, ct) is { } failure)
            {
                return failure;
            }

            // Il percorso della richiesta comprende PathBase e gli eventuali gruppi che contengono il CRUD
            var collectionPath = http.Request.PathBase.Add(http.Request.Path).ToUriComponent().TrimEnd('/');

            // La chiave va codificata: spazi, '#', '?' o caratteri non ASCII renderebbero errato l'header
            var id = Uri.EscapeDataString(FormatKey(idSelector(entity)));

            SetETag(http.Response, await GetStoredETagAsync(db, entity, ct));

            return Results.Created($"{collectionPath}/{id}", toReadDto(entity));
        };
        group.MapPost("/", handler2)
        .WithValidation<TCreateDto>()
        .Produces<TReadDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .WithName($"{validationGroupName}_Create")
        .WithDescription($"Creates a new {entityName} entity.")
        .WithSummary($"Creates a new {entityName} entity.");

        // Update
        Delegate handler3 = async (TKey id, [FromBody] TUpdateDto dto, TDbContext db, HttpContext http, CancellationToken ct) =>
        {
            var entity = await FindActiveAsync<TEntity, TKey>(db, id, ct);

            if (entity is null)
            {
                return Results.NotFound();
            }

            if (!SatisfiesIfMatch(http.Request, GetETag(db, entity)))
            {
                return PreconditionFailed();
            }

            applyUpdate(entity, dto);
            db.Set<TEntity>().Update(entity);

            if (await SaveAsync<TEntity>(db, alreadyExistsKey, ct) is { } failure)
            {
                return failure;
            }

            SetETag(http.Response, await GetStoredETagAsync(db, entity, ct));

            return Results.NoContent();
        };
        group.MapPut("/{id}", handler3)
        .WithValidation<TUpdateDto>()
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed)
        .WithName($"{validationGroupName}_Update")
        .WithDescription($"Updates an existing {entityName} entity.")
        .WithSummary($"Updates an existing {entityName} entity.");

        // Delete
        Delegate handler4 = async (TKey id, TDbContext db, HttpContext http, CancellationToken ct) =>
        {
            var entity = await FindActiveAsync<TEntity, TKey>(db, id, ct);

            if (entity is null)
            {
                return Results.NotFound();
            }

            if (!SatisfiesIfMatch(http.Request, GetETag(db, entity)))
            {
                return PreconditionFailed();
            }

            db.Set<TEntity>().Remove(entity);

            return await SaveAsync<TEntity>(db, alreadyExistsKey: null, ct) ?? Results.NoContent();
        };
        group.MapDelete("/{id}", handler4)
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed)
        .WithName($"{validationGroupName}_Delete")
        .WithDescription($"Deletes an existing {entityName} entity.")
        .WithSummary($"Deletes an existing {entityName} entity.");

        return group;
    }

    // Il testo della chiave nel percorso. Per date e orari il formato invariante contiene "/" o perde secondi e frazioni
    private static string FormatKey<TKey>(TKey key) => key switch
    {
        DateTime or DateTimeOffset or DateOnly or TimeOnly => ((IFormattable)key).ToString("O", CultureInfo.InvariantCulture),
        _ => Convert.ToString(key, CultureInfo.InvariantCulture) ?? string.Empty
    };

    // L'ETag è l'impronta dei token di concorrenza del modello; senza token non c'è
    private static string? GetETag(DbContext db, object entity)
    {
        var entry = db.Entry(entity);

        return ComputeETag(entry.Metadata, property => entry.Property(property.Name).CurrentValue);
    }

    // Dopo un salvataggio i token si rileggono: il database può restituirli diversi da come sono in memoria (Kind, precisione, scala)
    private static async Task<string?> GetStoredETagAsync(DbContext db, object entity, CancellationToken cancellationToken)
    {
        var entry = db.Entry(entity);

        if (!entry.Metadata.GetProperties().Any(IsVersion))
        {
            return null;
        }

        var stored = await entry.GetDatabaseValuesAsync(cancellationToken);

        return stored is null ? null : ComputeETag(entry.Metadata, property => stored[property]);
    }

    private static string? ComputeETag(IEntityType entityType, Func<IProperty, object?> valueOf)
    {
        // Si usa il valore scritto nel database: un tipo con value converter può non avere nulla da serializzare
        var versions = entityType.GetProperties()
            .Where(IsVersion)
            .Select(property =>
            {
                var value = valueOf(property);
                var converter = property.GetTypeMapping().Converter;

                return converter is null ? value : converter.ConvertToProvider(value);
            })
            .ToArray();

        return versions.Length == 0 ? null : $"\"{Convert.ToBase64String(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(versions)))}\"";
    }

    // TenantId è un token di concorrenza solo per proteggere le scritture: non cambia mai e non dice la versione
    private static bool IsVersion(IProperty property) => property.IsConcurrencyToken && property.FindAnnotation(TenantAnnotation.Name) is null;

    private static void SetETag(HttpResponse response, string? eTag)
    {
        if (eTag is not null)
        {
            response.Headers.ETag = eTag;
        }
    }

    // If-Match usa il confronto forte; "*" vale per qualunque versione. Un header presente ma illeggibile non è soddisfatto
    private static bool SatisfiesIfMatch(HttpRequest request, string? eTag)
    {
        if (!request.Headers.ContainsKey(HeaderNames.IfMatch))
        {
            return true;
        }

        var current = eTag is null ? null : new EntityTagHeaderValue(eTag);

        return request.GetTypedHeaders().IfMatch.Any(tag => tag.Equals(EntityTagHeaderValue.Any)
            || (current is not null && tag.Compare(current, useStrongComparison: true)));
    }

    // null se il salvataggio riesce, altrimenti la risposta da restituire. Senza alreadyExistsKey i duplicati non si traducono
    private static async Task<IResult?> SaveAsync<TEntity>(DbContext db, string? alreadyExistsKey, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);

            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }
        // Entries dice quali entità erano nel comando fallito, o in tutto il batch (PostgreSQL, SQL Server): il duplicato di un'altra
        // entità resta un errore solo se salvata a parte. Senza voci indicate dal provider vale il 409
        catch (DbUpdateException exception) when (alreadyExistsKey is not null && exception.IsUniqueViolation()
            && (exception.Entries.Count == 0 || exception.Entries.Any(entry => entry.Entity is TEntity)))
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: alreadyExistsKey);
        }
        catch (TenantViolationException)
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "ERROR_TENANT_FORBIDDEN");
        }
    }

    // La stessa forma del 422 della validazione, compreso il formato di errors scelto in ValidationOptions, come dichiara OpenAPI
    private static IResult KeyNotAllowed(HttpContext http, string keyName)
    {
        const string errorKey = "ERROR_KEY_NOT_ALLOWED";
        var format = http.RequestServices.GetRequiredService<IOptions<ValidationOptions>>().Value.ErrorResponseFormat;
        object errors = format == ErrorResponseFormat.Default
            ? new Dictionary<string, string[]> { [keyName] = [errorKey] }
            : new[] { new { Name = keyName, Message = errorKey } };

        return Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: errorKey,
            detail: "The key must not be empty, '.' or '..' and must not contain '/'.", instance: http.Request.Path,
            extensions: new Dictionary<string, object?> { ["errors"] = errors });
    }

    private static IResult PreconditionFailed() =>
        Results.Problem(statusCode: StatusCodes.Status412PreconditionFailed, title: "ERROR_PRECONDITION_FAILED");

    private static IResult ConcurrencyConflict() =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "ERROR_CONCURRENCY_CONFLICT");

    // Le rotte /{id} e il parametro TKey richiedono una chiave semplice di tipo TKey: meglio fermare l'avvio che rispondere 500
    private static void EnsureSingleKey<TEntity, TKey, TDbContext>(IServiceProvider services) where TDbContext : DbContext
    {
        var scope = services.CreateAsyncScope();

        try
        {
            var model = scope.ServiceProvider.GetRequiredService<TDbContext>().Model;
            var key = model.FindEntityType(typeof(TEntity))?.FindPrimaryKey()
                ?? throw new InvalidOperationException($"MapCrudEndpoints needs an entity with a primary key: {typeof(TEntity).Name} " +
                    $"has none in the model of {typeof(TDbContext).Name}.");

            if (key.Properties.Count > 1)
            {
                throw new InvalidOperationException($"MapCrudEndpoints does not support composite keys: {typeof(TEntity).Name} has the key " +
                    $"({string.Join(", ", key.Properties.Select(property => property.Name))}). Map its endpoints by hand.");
            }

            if (key.Properties[0].ClrType != typeof(TKey))
            {
                throw new InvalidOperationException($"MapCrudEndpoints was given the key type {typeof(TKey).Name}, but the key of " +
                    $"{typeof(TEntity).Name} is {key.Properties[0].ClrType.Name}.");
            }
        }
        finally
        {
            // Attesa bloccante voluta, una sola volta all'avvio: il metodo è sincrono e la chiusura sincrona dello scope
            // fallisce se contiene un servizio che implementa solo IAsyncDisposable
            scope.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    // Query di sola lettura che esclude i record cancellati logicamente, anche senza query filter nel DbContext.
    private static IQueryable<TEntity> QueryActive<TEntity>(DbContext db) where TEntity : class
    {
        var query = db.Set<TEntity>().AsNoTracking();

        return typeof(ISoftDelete).IsAssignableFrom(typeof(TEntity))
            ? query.Where(entity => !EF.Property<bool>(entity, nameof(ISoftDelete.IsDeleted)))
            : query;
    }

    private static async Task<TEntity?> FindActiveAsync<TEntity, TKey>(DbContext db, TKey id, CancellationToken cancellationToken)
        where TEntity : class where TKey : notnull
    {
        var entity = await db.Set<TEntity>().FindAsync([id], cancellationToken);

        return entity is ISoftDelete { IsDeleted: true } ? null : entity;
    }
}
