using ClinicBooking.Application.Journal.Patients;

namespace ClinicBooking.Web.Features.PatientSelection;

public sealed class SelectedPatientState
{
    public JournalPatientDetails? Selected { get; private set; }
    public event Action? Changed;

    public void Select(JournalPatientDetails patient)
    {
        Selected = patient;
        Changed?.Invoke();
    }

    public void Clear()
    {
        Selected = null;
        Changed?.Invoke();
    }
}

