using AppTiemposV3.SharedClases.Constants;
using AppTiemposV3.SharedClases.Contracts;
using AppTiemposV3.SharedClases.DTOs;
using AppTiemposV3.SharedClases.DTOs.Categories;
using AppTiemposV3.SharedClases.DTOs.Requeriments;
using AppTiemposV3.SharedClases.Enums;
using AppTiemposV3.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using static AppTiemposV3.SharedClases.DTOs.ServiceResponse;
using static AppTiemposV3.SharedClases.Policies.EtapaPolicy;
using static NanoidDotNet.Nanoid;
using static NanoidDotNet.Nanoid.Alphabets;

namespace AppTiemposV3.Web.Pages.Requeriments.Modals;

public partial class EditRequeriment : ComponentBase
{
    //#region Inyeccion de dependencias
    [Inject] private IJSRuntime? JS { get; set; }
    [Inject] private IRequerimentContract<RequerimentResponseDto> RequerimentsService { get; set; } = null!;
    [Inject] private ICategoryContract<CategoryResponseDto> CategoriesService { get; set; } = null!;
    [Inject] private ColorService ColorService { get; set; } = null!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = null!;
    //#endregion

    //#region parametros configurables
    [Parameter] public Guid Id { get; set; }
    [Parameter] public Guid IdAlert { get; set; }
    [Parameter] public EventCallback<SavedEventArgs> OnSaved { get; set; }
    //#endregion

    //#region Variables
    private bool isSuccess = false;
    private string IdModalStr = Generate(LowercaseLettersAndDigits, 10);
    private bool isErrorNReq = false;
    private ElementReference showModalRef2;
    private MarkupString messageErrorNReq = new MarkupString("");
    private MarkupString? messageSuccess = new MarkupString("");
    private string Titulo { get; set; } = string.Empty;
    private bool IsLoadingData = true;
    private bool IsLoading = false;
    private string _cssConjuntosCambios = "flex h-10 w-full rounded-md border border-[hsl(var(--input))] bg-[hsl(var(--background))] px-3 py-2 text-[hsl(var(--base))] ring-offset-[hsl(var(--background))] file:border-0 file:bg-[hsl(var(--transparent))] file:text-sm file:font-medium file:text-[hsl(var(--foreground))] placeholder:text-[hsl(var(--muted-foreground))] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-1 disabled:cursor-not-allowed disabled:opacity-50 md:text-sm font-medium bg-white dark:bg-gray-700 border-gray-300 dark:border-gray-600 text-gray-900 dark:text-white placeholder-gray-500 dark:placeholder-gray-400";
    private Dictionary<string, (string Mensaje, bool EsExitoso)> mensajes = new();

    UpdateRequerimentDto requerimentUpDto = new()
    {
        Id = Guid.Empty,
        ReqID = null,
        Titulo = null,
        Cliente = null,
        CategoryId = default
    };

    private ElementReference showModalRef;
    private ElementReference closeModalRef;
    private RequerimentResponseDto? _originalRequerimentData;

    private DataResponse<RequerimentResponseDto>? requeriment;

    private Areas _areaUsuario = Areas.None;

    private static readonly HashSet<string> SlugsIncidente = new(StringComparer.OrdinalIgnoreCase)
    {
        "incidente-no-critico",
        "incidente-externo",
        "incidente-critico",
        "incidente-de-usuario",
        "incidente-de-implementacion",
        "incidente-interno",
        "incidente-de-configuracion",
    };

    private List<CategoryResponseDto> _categories = new();
    private string? _slugCategoriaSeleccionada;

    private readonly List<Etapas> OptionsEtapas = Enum.GetValues<Etapas>()
    .Where(e => e != Etapas.None)
    .ToList();
    private Etapas EtapaSeleccionada { get; set; }
    private bool _etapaEditadaManualmente;
    private const string StoryPointEvaluacion = "0.00";

    private bool EsEvaluacion => EtapaSeleccionada == Etapas.Evaluacion;
    private bool EsIncidente =>
    _slugCategoriaSeleccionada is not null && SlugsIncidente.Contains(_slugCategoriaSeleccionada);

    private bool IsCategoryIdSelected = false;
    private List<string> OptionsCategories = new() { };
    private Guid IdModalCategory = Guid.NewGuid();

    private static readonly HashSet<string> SlugsNuevo = new(StringComparer.OrdinalIgnoreCase)
    {
        "nuevo"
    };

    private bool EsNuevo => _slugCategoriaSeleccionada is not null && SlugsNuevo.Contains(_slugCategoriaSeleccionada);

    private string? CategoriaSeleccionada = "";

    //#endregion

    //#region Inicializacion
    protected override async Task OnInitializedAsync()
    {
        AuthenticationState state = await AuthStateProvider.GetAuthenticationStateAsync();
        string? claim = state.User.FindFirst(CustomClaimTypes.Area)?.Value;

        if (Enum.TryParse(claim, ignoreCase: true, out Areas area) && Enum.IsDefined(area))
            _areaUsuario = area;

        AplicarReglaDeEtapa();
    }
    //#endregion

    private List<Estados> OptionsEstados = Enum.GetValues(typeof(Estados))
            .Cast<Estados>()
            .Where(e => e != Estados.None)
            .ToList();

    private Estados? EstadoSeleccionadaNullable = null;

    private Estados EstadoSeleccionada
    {
        get => EstadoSeleccionadaNullable ?? default; // default es el primer valor del enum
        set => EstadoSeleccionadaNullable = value;
    }

    private Task OnEstadoSelectedChanged(Estados value)
    {
        EstadoSeleccionada = value;
        requerimentUpDto!.Estado = value;
        return Task.CompletedTask;
    }

    private void AplicarReglaDeEtapa()
    {
        if (!_etapaEditadaManualmente)
        {
            Etapas sugerida = ObtenerDefault(_areaUsuario, EsIncidente);
            EtapaSeleccionada = sugerida;
            requerimentUpDto.EtapaActual = sugerida;
            _etapaEditadaManualmente = false;
        }

        SincronizarStoryPoint();
    }

    private Task OnEtapaSelectedChanged(Etapas value)
    {
        _etapaEditadaManualmente = true;
        EtapaSeleccionada = value;
        requerimentUpDto!.EtapaActual = value;
        SincronizarStoryPoint();
        return Task.CompletedTask;
    }

    public async Task ShowAsync(Guid id)
    {
        Id = id;
        await JS!.InvokeVoidAsync("modalHelpers.clickElement", showModalRef);
        IsLoadingData = true;
        StateHasChanged();
        await GetAllCategories();
        await LoadDataReq(id);
    }

    private async Task LoadDataReq(Guid id, bool loadingData = true)
    {
        IsLoadingData = loadingData;
        StateHasChanged();
        try
        {
            requeriment = await RequerimentsService.GetRequerimentporId(id);

            if (requeriment?.Data != null)
            {
                _originalRequerimentData = System.Text.Json.JsonSerializer.Deserialize<RequerimentResponseDto>(
                    System.Text.Json.JsonSerializer.Serialize(requeriment.Data)
                );

                requerimentUpDto.Id = (Guid)requeriment.Data.Id!;
                requerimentUpDto.ReqID = requeriment.Data.ReqID;
                requerimentUpDto.Titulo = requeriment.Data.Titulo;
                Titulo = requeriment.Data.Titulo!;
                requerimentUpDto.Cliente = requeriment.Data.Cliente;
                requerimentUpDto.StoryPoint = requeriment.Data.StoryPoint;
                requerimentUpDto.Url = requeriment.Data.Url;
                requerimentUpDto.Descripcion = requeriment.Data.Descripcion;
                requerimentUpDto.CategoryId = requeriment.Data.Category.Id;
                requerimentUpDto.ConjuntoCambios = requeriment.Data.ConjuntoCambios;

                SeleccionarCategoria(requeriment.Data.Category.Name, aplicarRegla: false);
                await OnEstadoSelectedChanged(requeriment.Data.Estado);

                EtapaSeleccionada = requeriment.Data.EtapaActual;
                requerimentUpDto.EtapaActual = requeriment.Data.EtapaActual;
                _etapaEditadaManualmente = false;
                SincronizarStoryPoint();
            }

            StateHasChanged();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
        finally
        {
            IsLoadingData = false;
            StateHasChanged();
        }
    }
    private async Task Limpiar()
    {
        IsLoadingData = true;
        StateHasChanged();

        try
        {
            if (_originalRequerimentData != null)
            {
                requerimentUpDto.Id = _originalRequerimentData.Id;
                requerimentUpDto.ReqID = _originalRequerimentData.ReqID;
                requerimentUpDto.Titulo = _originalRequerimentData.Titulo;
                Titulo = _originalRequerimentData.Titulo ?? string.Empty;
                requerimentUpDto.Cliente = _originalRequerimentData.Cliente;
                requerimentUpDto.StoryPoint = _originalRequerimentData.StoryPoint;
                requerimentUpDto.Url = _originalRequerimentData.Url;
                requerimentUpDto.Descripcion = _originalRequerimentData.Descripcion;
                requerimentUpDto.CategoryId = _originalRequerimentData.Category.Id;
                requerimentUpDto.ConjuntoCambios = _originalRequerimentData.ConjuntoCambios;

                SeleccionarCategoria(_originalRequerimentData.Category.Name, aplicarRegla: false);

                await OnEstadoSelectedChanged(_originalRequerimentData.Estado);

                EtapaSeleccionada = _originalRequerimentData.EtapaActual;
                requerimentUpDto.EtapaActual = _originalRequerimentData.EtapaActual;
                _etapaEditadaManualmente = false;
                SincronizarStoryPoint();

                isErrorNReq = false;
            }

            await Task.Delay(250);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al limpiar formulario: {ex.Message}");
        }
        finally
        {
            IsLoadingData = false;
            StateHasChanged();
        }
    }


    private async Task SendEditRequeriment()
    {
        IsLoading = true;
        isErrorNReq = false;
        StateHasChanged();

        try
        {
            if (requeriment?.Data.EtapaActual != Etapas.Validacion && requerimentUpDto.Estado == Estados.Finalizado)
            {
                DataResponse<bool> isValidated = await RequerimentsService.HaveActivityInValidateAndFinishState(requeriment!.Data.Id);

                if (!isValidated.Data)
                {
                    await JS!.InvokeVoidAsync("modalHelpers.clickElement", showModalRef2);
                    return;
                }
            }

            await EjecutarActualizacionAsync(requerimentUpDto);
        }
        catch (Exception ex)
        {
            isErrorNReq = true;
            messageErrorNReq = new MarkupString(ex.Message);
        }
    }

    private void HandleCancel(bool rsp)
    {
        IsLoading = rsp;
        StateHasChanged();
    }

    private async Task HandleConfirm(UpdateRequerimentDto? dto)
    {
        if (dto is null) return;

        IsLoading = true;
        isErrorNReq = false;
        StateHasChanged();

        await EjecutarActualizacionAsync(dto);
        
    }

    private async Task EjecutarActualizacionAsync(UpdateRequerimentDto dto)
    {
        try
        {
            GeneralResponse? response = await RequerimentsService!.UpdateRequeriment(dto.Id, dto);

            if (response?.Flag == true)
            {
                await JS!.InvokeVoidAsync("modalHelpers.clickElement", closeModalRef);

                SavedEventArgs args = new()
                {
                    Message = response.Message,
                    Success = response.Flag
                };

                await Limpiar();
                await OnSaved.InvokeAsync(args);
            }
            else
            {
                isErrorNReq = true;
                messageErrorNReq = (MarkupString)(response?.Message?.Replace("\n", "<br />") ?? "Error desconocido");
            }
        } catch(Exception ex)
        {
            isErrorNReq = true;
            messageErrorNReq = new MarkupString(ex.Message);
            Console.Error.WriteLine($"Error actualizando el requerimiento: {ex}");
        }
        finally
        {
            IsLoading = false;
            StateHasChanged();
        }
    }

    private async Task SafeRunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error en fire & forget: {ex}");
        }
    }


    private async Task OnResetEditReq(Guid id)
    {
        await LoadDataReq(id, false);
    }

    private async Task HandleCategorySaved()
    {
        await GetAllCategories(); // refrescar categorías
    }

    private void HandleCategorySelected(string categoryName)
    {
        OnCategorySelectedChanged(categoryName);
    }

    private async Task HandleCategorySuccess(MarkupString msg)
    {
        await ShowSuccess(msg);
    }

    private async Task ShowSuccess(MarkupString message)
    {
        messageSuccess = message;
        StateHasChanged();

        // esperar 3 segundos
        await Task.Delay(5000);

        messageSuccess = null;
        StateHasChanged();

        isSuccess = false;
    }

    private void SincronizarStoryPoint()
    {
        if (EsEvaluacion)
        {
            requerimentUpDto.StoryPoint = StoryPointEvaluacion;
        }
        else if (requerimentUpDto.StoryPoint == StoryPointEvaluacion)
        {
            requerimentUpDto.StoryPoint = null!;
        }
    }

    public async Task GetAllCategories()
    {
        try
        {
            DataAResponse<CategoryResponseDto> categories = await CategoriesService.GetAllCategories();
            OptionsCategories = categories.Data.Select(x => x.Name).ToList()!;
            _categories = categories.Data.ToList()!;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }

    private Task OnCategorySelectedChanged(string value)
    {
        SeleccionarCategoria(value, aplicarRegla: true);
        return Task.CompletedTask;
    }

    private void SeleccionarCategoria(string value, bool aplicarRegla)
    {
        CategoriaSeleccionada = value;
        _slugCategoriaSeleccionada = _categories.FirstOrDefault(c => c.Name == value)?.Slug;

        if (aplicarRegla)
            AplicarReglaDeEtapa();

        _ = SafeRunAsync(async () =>
        {
            DataResponse<Guid> categoryId = await CategoriesService.GetCategoryIdPorNombre(value);
            requerimentUpDto.CategoryId = categoryId.Data;
            IsCategoryIdSelected = true;
            StateHasChanged();
        });
    }


    private void HandleInput(ChangeEventArgs e)
    {
        string value = e.Value?.ToString() ?? string.Empty;

        // 1️⃣ limpiar todo lo que NO sea dígito ni coma
        value = new string(value.Where(c => char.IsDigit(c) || c == ',').ToArray());

        // 2️⃣ si termina en coma → agregar cambio
        if (value.EndsWith(","))
        {
            string numero = value.TrimEnd(',');

            if (!string.IsNullOrWhiteSpace(numero))
            {
                requerimentUpDto.CambioInput = numero;
                requerimentUpDto.AddCambioFromInput();
            }

            requerimentUpDto.CambioInput = "";
            return;
        }

        // 3️⃣ seguir escribiendo normalmente
        requerimentUpDto.CambioInput = value;
    }
}