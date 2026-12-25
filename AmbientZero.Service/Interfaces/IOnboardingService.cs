using AmbientZero.Service.Models.Response;

namespace AmbientZero.Service.Interfaces
{
    public interface IOnboardingService
    {
        OnboardingValidationResult ValidateOnboardingStatus();
        bool ValidateOnboardingSetup();
        void SaveLanguage(string lang);
        void SaveUnit(string unit);
        void SaveTimeZone(string timeZone);
        bool SaveAdminPassword(string password);
        bool FinishOnboardingSetup();
        bool FinishOnboardingTour();
    }
}
