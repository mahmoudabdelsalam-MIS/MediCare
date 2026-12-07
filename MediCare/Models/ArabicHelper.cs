namespace MediCare.Models
{
    public static class ArabicHelper
    {
        public static string TranslateDay(string? day)
        {
            if (string.IsNullOrWhiteSpace(day)) return "";
            return day.Trim().ToLowerInvariant() switch
            {
                "saturday" => "السبت",
                "sunday" => "الأحد",
                "monday" => "الاثنين",
                "tuesday" => "الثلاثاء",
                "wednesday" => "الأربعاء",
                "thursday" => "الخميس",
                "friday" => "الجمعة",
                _ => day
            };
        }

        public static string TranslateAppointmentStatus(string? status)
        {
            return (status ?? "").Trim().ToLowerInvariant() switch
            {
                "scheduled" => "مؤكد",
                "pending" => "قيد الانتظار",
                "checkedin" => "حضر بالطابور",
                "completed" => "مكتمل",
                "cancelled" => "ملغي",
                _ => status ?? ""
            };
        }

        public static string TranslateQueueStatus(string? status)
        {
            return (status ?? "").Trim().ToLowerInvariant() switch
            {
                "waiting" => "في الانتظار",
                "called" => "تم النداء",
                "serving" => "داخل الكشف",
                "completed" => "مكتمل",
                "skipped" => "تم التخطي",
                "cancelled" => "ملغي",
                _ => status ?? ""
            };
        }

        public static string TranslateRole(string? role)
        {
            return (role ?? "").Trim().ToLowerInvariant() switch
            {
                "patient" => "مريض",
                "doctor" => "طبيب",
                "receptionist" => "موظف استقبال",
                "admin" => "مدير النظام",
                _ => role ?? ""
            };
        }

        public static string TranslateGender(string? gender)
        {
            return (gender ?? "").Trim().ToLowerInvariant() switch
            {
                "male" => "ذكر",
                "female" => "أنثى",
                _ => gender ?? "-"
            };
        }
    }
}
