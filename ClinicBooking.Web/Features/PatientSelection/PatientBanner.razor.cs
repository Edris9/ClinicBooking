using ClinicBooking.Domain.Journal;
using Microsoft.AspNetCore.Components;

namespace ClinicBooking.Web.Features.PatientSelection;

public sealed partial class PatientBanner : ComponentBase, IDisposable
{
    [Inject] public SelectedPatientState PatientState { get; set; } = null!;
    [Parameter] public IReadOnlyList<Allergy>? Allergies { get; set; }

    private int Age
    {
        get
        {
            var patient = PatientState.Selected;
            if (patient is null)
            {
                return 0;
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            var age = today.Year - patient.BirthDate.Year;
            return patient.BirthDate > today.AddYears(-age) ? age - 1 : age;
        }
    }

    protected override void OnInitialized() => PatientState.Changed += StateChanged;
    private void StateChanged() => _ = InvokeAsync(StateHasChanged);
    private void Clear() => PatientState.Clear();
    public void Dispose() => PatientState.Changed -= StateChanged;
}
