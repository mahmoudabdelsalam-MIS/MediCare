using System.Diagnostics;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Data;
using MediCare.Models;
using MediCare.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace MediCare.Controllers
{
    public class HomeController : Controller
    {
        private readonly IDoctorService _doctorService;
        private readonly ISpecializationService _specializationService;
        private readonly IWorkingHourService _workingHourService;
        private readonly ApplicationDbContext _db;
        private readonly SiteContentService _siteContent;
        private readonly IMemoryCache _cache;

        public HomeController(
            IDoctorService doctorService,
            ISpecializationService specializationService,
            IWorkingHourService workingHourService,
            ApplicationDbContext db,
            SiteContentService siteContent,
            IMemoryCache cache)
        {
            _doctorService = doctorService;
            _specializationService = specializationService;
            _workingHourService = workingHourService;
            _db = db;
            _siteContent = siteContent;
            _cache = cache;
        }

        public async Task<IActionResult> Index()
        {
            var allDoctors = (await _doctorService.GetAllAsync()).Where(d => d.IsActive).ToList();
            var specs = (await _specializationService.GetAllAsync()).ToList();

            var featured = allDoctors.FirstOrDefault();
            var hours = featured != null
                ? (await _workingHourService.GetByDoctorIdAsync(featured.DoctorId)).ToList()
                : new List<MediCare.BLL.DTOs.WorkingHourDto>();

            var nextDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            if (hours.Any())
            {
                for (int i = 0; i < 14; i++)
                {
                    var candidate = DateOnly.FromDateTime(DateTime.Today.AddDays(i));
                    var dayName = candidate.DayOfWeek.ToString();
                    if (hours.Any(h => string.Equals(h.DayOfWeek, dayName, StringComparison.OrdinalIgnoreCase)))
                    {
                        if (i == 0 && DateTime.Now.TimeOfDay >= new TimeSpan(16, 0, 0)) continue;
                        nextDate = candidate;
                        break;
                    }
                }
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            var cms = _siteContent.GetAll();
            var vm = new HomeIndexViewModel
            {
                FeaturedDoctors = allDoctors.Take(3).ToList(),
                Specializations = specs,
                FeaturedDoctorHours = hours,
                Partners = cms.Partners,
                Faqs = cms.Faqs,
                Testimonials = cms.Testimonials,
                TotalDoctors = allDoctors.Count,
                TotalPatients = await _db.Patients.CountAsync(),
                TotalAppointments = await _db.Appointments.CountAsync(),
                ActiveQueueCount = await _db.QueueTickets.CountAsync(q =>
                    q.Appointment.AppointmentDate == today &&
                    (q.Status == "Waiting" || q.Status == "Called" || q.Status == "Serving")),
                NextAvailableDate = nextDate
            };

            return View(vm);
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AskBot([FromForm] string? message)
        {
            var raw = (message ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Json(new
                {
                    reply = "أهلاً بك! اكتب لي الأعراض اللي حاسس بيها (مثل: صداع، ألم في الصدر، سخونية، طفح جلدي، وجع ظهر، مغص) وسأساعدك بتقييم مبدئي وأرشح لك الطبيب المناسب.",
                    diagnosisTitle = "مساعد MediCare الطبي",
                    specialization = "",
                    advice = "",
                    disclaimer = "",
                    isEmergency = false,
                    canBook = User.IsInRole("Patient") || User.Identity?.IsAuthenticated != true,
                    doctors = Array.Empty<object>()
                });
            }

            var text = NormalizeArabic(raw);
            List<DoctorDto> activeDoctors;
            List<SpecializationDto> allSpecs;
            try
            {
                activeDoctors = (await _cache.GetOrCreateAsync("mc_bot_doctors", async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                    return (await _doctorService.GetAllAsync()).Where(d => d.IsActive).ToList();
                })) ?? new List<DoctorDto>();

                allSpecs = (await _cache.GetOrCreateAsync("mc_bot_specs", async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                    return (await _specializationService.GetAllAsync()).ToList();
                })) ?? new List<SpecializationDto>();
            }
            catch
            {
                activeDoctors = new List<DoctorDto>();
                allSpecs = new List<SpecializationDto>();
            }
            var canBook = User.IsInRole("Patient") || User.Identity?.IsAuthenticated != true;

            bool HasAny(params string[] terms) => terms.Any(t => text.Contains(NormalizeArabic(t)));

            // 1. Emergency Red Flags Check
            if (HasAny("اغماء", "اغمي", "نزيف حاد", "نزيف شديد", "مش قادر اتنفس", "اختناق", "الم صدر شديد", "وجع صدر شديد", "ذبحه", "جلطه"))
            {
                var cardioDocs = activeDoctors
                    .Where(d => NormalizeArabic(d.SpecializationName).Contains("قلب") || NormalizeArabic(d.SpecializationName).Contains("cardio"))
                    .Take(2)
                    .Select(d => new
                    {
                        d.DoctorId,
                        d.FullName,
                        d.SpecializationName,
                        d.ConsultationFee,
                        d.YearsOfExperience,
                        bookUrl = Url.Action("Details", "Doctors", new { id = d.DoctorId })
                    }).ToList();

                return Json(new
                {
                    reply = "الأعراض التي ذكرتها قد تكون حالة طارئة تستدعي تدخلاً طبياً فورياً. يُرجى التوجه فوراً إلى أقرب قسم طوارئ أو الاتصال بالإسعاف (123) وعدم الانتظار.",
                    diagnosisTitle = "تنبيه طوارئ عاجل",
                    specialization = "الطوارئ / أمراض القلب والأوعية الدموية",
                    advice = "حافظ على هدوئك، اجلس في وضع مريح، واطلب المساعدة الطبية العاجلة فوراً.",
                    disclaimer = "تنبيه: هذا التقييم استرشادي مبدئي ولا يغني أبداً عن الطوارئ أو الكشف المباشر.",
                    isEmergency = true,
                    canBook,
                    doctors = cardioDocs
                });
            }

            // 2. Context-Aware Weighted Symptom Rules mapped to Real Specializations
            // Pediatric context indicator (e.g., "سخونية طفل", "ابني سخن وكحة", "بنتي عندها مغص") ALWAYS prioritizes Pediatrics!
            bool isChildContext = HasAny(
                "طفل", "طفلي", "طفله", "اطفال", "ابني", "بنتي", "ولدي", "ولادي",
                "بيبي", "رضيع", "مولود", "نونو", "عيل", "عيالي", "تطعيم", "رضاعه", "تسنين");

            var rules = new[]
            {
                new
                {
                    Key = "Pediatrics",
                    SpecKeywords = new[] { "اطفال", "ولاده", "pediatr" },
                    DefaultSpec = "طب الأطفال وحديثي الولادة",
                    StrongSymptoms = new[] { "طفل", "طفلي", "طفله", "اطفال", "ابني", "بنتي", "ولدي", "ولادي", "بيبي", "رضيع", "مولود", "نونو", "تطعيم", "رضاعه", "تسنين", "سخونيه طفل", "حراره طفل" },
                    MildSymptoms = new[] { "سخن", "سخونيه", "حراره", "كحه", "برد", "مغص", "ترجيع", "اسهال", "زكام" },
                    Diagnosis = "تقييم مبدئي: متابعة حالة طفل / عدوى موسمية",
                    Reply = "الأعراض المذكورة لدى الطفل (مثل ارتفاع الحرارة أو الكحة أو البرد أو المغص) شائعة وتحدث غالباً بسبب عدوى فيروسية أو نزلة برد أو اضطراب بسيط بالمعدة. يُنصح بفحص الطفل لدى طبيب الأطفال لتحديد العلاج والجرعة الدقيقة المناسبة لعمره ووزنه.",
                    Advice = "قِس درجة حرارة الطفل بانتظام، اعمل كمادات ماء فاتر عند ارتفاع الحرارة، واحرص على إعطائه سوائل كافية وتجنب أي دواء بدون وصفة طبيب أطفال."
                },
                new
                {
                    Key = "Cardiology",
                    SpecKeywords = new[] { "قلب", "اوعيه", "cardio" },
                    DefaultSpec = "أمراض القلب والأوعية الدموية",
                    StrongSymptoms = new[] { "قلب", "قلبي", "صدر", "صدري", "خفقان", "ضربات", "بيدق", "نهجان", "ضيق تنفس", "ضيق في النفس", "ضغط", "ضغطي", "شرايين", "نغزه", "نغزات", "رفرفه", "تورم القدم", "مكتوم" },
                    MildSymptoms = new[] { "نفس", "دوخه", "ارهاق" },
                    Diagnosis = "تقييم مبدئي: أعراض قلبية أو اضطراب في ضغط الدم",
                    Reply = "بناءً على الأعراض التي وصفتها، قد تكون مرتبطة بإجهاد في عضلة القلب أو ارتفاع/تذبذب في ضغط الدم أو تسارع ضربات القلب. يُنصح بحجز كشف لدى أخصائي أمراض القلب لعمل فحص سريري ورسم قلب للاطمئنان.",
                    Advice = "تجنب المجهود البدني والمنبهات (القهوة والتدخين)، وقِس ضغط الدم في وضع الراحة لحين زيارة الطبيب."
                },
                new
                {
                    Key = "Dermatology",
                    SpecKeywords = new[] { "جلد", "تجميل", "derma" },
                    DefaultSpec = "الأمراض الجلدية والتجميل",
                    StrongSymptoms = new[] { "جلد", "جلدي", "حكه", "هرش", "بيهرش", "طفح", "احمرار", "حساسيه", "اكزيما", "حبوب", "حب شباب", "شعر", "تساقط", "قشره", "بقع", "بشره", "ليزر", "فطريات", "تسلخات", "دمامل", "ارتكاريا", "صدفيه", "بهاق", "بثور" },
                    MildSymptoms = new[] { "حرق", "جفاف", "التهاب" },
                    Diagnosis = "تقييم مبدئي: التهاب أو حساسية جلدية",
                    Reply = "الأعراض التي ذكرتها تشير غالباً إلى حساسية جلدية أو التهاب جلدي (مثل الإكزيما أو التهاب تلامسي) أو مشكلة بالبشرة والشعر. يُفضل الكشف لدى طبيب الجلدية لتحديد السبب ووصف العلاج الموضعي المناسب.",
                    Advice = "تجنب حك المنطقة المصابة أو استخدام كريمات تحتوي على كورتيزون بدون وصفة، واستخدم غسولاً لطيفاً خالياً من العطور."
                },
                new
                {
                    Key = "Orthopedics",
                    SpecKeywords = new[] { "عظام", "مفاصل", "ortho" },
                    DefaultSpec = "جراحة العظام والمفاصل",
                    StrongSymptoms = new[] { "عظم", "عظام", "عضمي", "مفاصل", "مفصل", "مفاصلي", "ركبه", "ركبتي", "ظهر", "ظهري", "ضهري", "عمود فقري", "فقرات", "غضروف", "عرق النسا", "رقبه", "رقبتي", "كتف", "كتفي", "كسر", "التواء", "خشونه", "كعب", "شوكه عظميه", "تمزق", "جزع" },
                    MildSymptoms = new[] { "قدمي", "رجلي", "ايدي", "ذراعي", "اصابه", "ملاعب" },
                    Diagnosis = "تقييم مبدئي: إجهاد عضلي أو التهاب بالمفاصل والعظام",
                    Reply = "الألم الذي وصفته يرتبط غالباً بإجهاد عضلي أو التهاب في المفاصل والأوتار أو خشونة أو شد بالعمود الفقري. يُنصح بالفحص لدى طبيب جراحة العظام والمفاصل لتحديد إن كنت تحتاج لأشعة أو علاج طبيعي.",
                    Advice = "احصل على راحة وتجنب حمل أوزان ثقيلة أو حركات مفاجئة، ويمكن استخدام كمادات دافئة للشد العضلي أو باردة للتورم."
                },
                new
                {
                    Key = "Neurology",
                    SpecKeywords = new[] { "مخ", "اعصاب", "neuro" },
                    DefaultSpec = "المخ والأعصاب",
                    StrongSymptoms = new[] { "صداع", "مصدع", "دماغي", "راسي", "نصفي", "شقيقه", "اعصاب", "عصب", "تنميل", "رعشه", "دوار", "عدم اتزان", "ارق", "تشنج", "ذاكره", "نسيان", "مش بنام" },
                    MildSymptoms = new[] { "دوخه", "نوم", "هبوط" },
                    Diagnosis = "تقييم مبدئي: صداع أو إجهاد عصبي / التهاب أعصاب",
                    Reply = "هذه الأعراض قد تشير إلى صداع توتري أو صداع نصفي (الشقيقة) أو التهاب في الأعصاب الطرفية أو إجهاد عصبي. يُنصح باستشارة طبيب المخ والأعصاب للتشخيص الدقيق والاطمئنان.",
                    Advice = "احرص على النوم الكافي، اشرب كمية مناسبة من الماء، وقلل من إجهاد العين أمام الشاشات."
                },
                new
                {
                    Key = "Internal",
                    SpecKeywords = new[] { "باطن", "هضمي", "internal" },
                    DefaultSpec = "الباطنة العامة والجهاز الهضمي",
                    StrongSymptoms = new[] { "بطن", "بطني", "معده", "معدتي", "قولون", "مغص", "اسهال", "امساك", "ترجيع", "قيء", "غثيان", "حموضه", "حرقان", "ارتجاع", "انتفاخ", "غازات", "عسر هضم", "قرحه", "جرثومه", "سكر", "سكري", "غده", "انيميا", "كبد", "كلي", "كليتي", "مسالك", "انفلونزا", "رشح", "زكام", "احتقان", "زور", "حلق" },
                    MildSymptoms = new[] { "سخونيه", "سخن", "حراره", "كحه", "برد", "ارهاق", "تعب", "همدان", "التهاب" },
                    Diagnosis = "تقييم مبدئي: اضطراب باطني أو جهاز هضمي / نزلة برد",
                    Reply = "الأعراض التي تشعر بها تتوافق مع حالات الباطنة العامة مثل التهاب المعدة أو القولون العصبي أو نزلة برد/إجهاد عام. يُنصح بالكشف في عيادة الباطنة العامة لتحديد السبب بدقة ووصف العلاج المناسب.",
                    Advice = "تناول وجبات خفيفة، ابتعد عن الأطعمة الحارة والدسمة، وأكثر من شرب السوائل الدافئة والماء."
                }
            };

            // Weighted score: Strong symptoms = 4 pts, Mild symptoms = 1 pt, Pediatric context = +12 pts for Pediatrics!
            var bestRule = rules
                .Select(r =>
                {
                    int strongHits = r.StrongSymptoms.Count(s => text.Contains(NormalizeArabic(s)));
                    int mildHits = r.MildSymptoms.Count(s => text.Contains(NormalizeArabic(s)));
                    int score = (strongHits * 4) + mildHits;
                    if (isChildContext && r.Key == "Pediatrics") score += 12;
                    return new { Rule = r, Score = score };
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .FirstOrDefault();

            if (bestRule != null)
            {
                var r = bestRule.Rule;
                var matchedSpec = allSpecs.FirstOrDefault(s =>
                    r.SpecKeywords.Any(k => NormalizeArabic(s.Name).Contains(k)));
                var specName = matchedSpec?.Name ?? r.DefaultSpec;

                // Tailor diagnosis badge dynamically to exact symptom mentioned
                var tailoredDiagnosis = r.Diagnosis;
                if (r.Key == "Pediatrics" && HasAny("سخونيه", "سخن", "حراره"))
                    tailoredDiagnosis = "تقييم مبدئي: ارتفاع حرارة لدى الطفل (طب الأطفال)";
                else if (r.Key == "Internal" && HasAny("حموضه", "حرقان", "ارتجاع", "معده", "معدتي"))
                    tailoredDiagnosis = "تقييم مبدئي: التهاب بالمعدة أو ارتجاع مريء";
                else if (r.Key == "Internal" && HasAny("قولون", "انتفاخ", "غازات"))
                    tailoredDiagnosis = "تقييم مبدئي: اضطراب بالقولون والجهاز الهضمي";
                else if (r.Key == "Neurology" && HasAny("صداع", "مصدع", "نصفي", "شقيقه"))
                    tailoredDiagnosis = "تقييم مبدئي: صداع توتري أو نصفي (المخ والأعصاب)";

                var matchedDocs = activeDoctors
                    .Where(d => r.SpecKeywords.Any(k => NormalizeArabic(d.SpecializationName).Contains(k)))
                    .Take(3)
                    .Select(d => new
                    {
                        d.DoctorId,
                        d.FullName,
                        d.SpecializationName,
                        d.ConsultationFee,
                        d.YearsOfExperience,
                        bookUrl = Url.Action("Details", "Doctors", new { id = d.DoctorId })
                    }).ToList();

                var extraNote = matchedDocs.Any()
                    ? $"رشحت لك الأطباء المتاحين حالياً في قسم ({specName}):"
                    : $"التخصص الأنسب لحالتك هو ({specName}). يمكنك أيضاً تصفح قائمة أطباء العيادة المتاحين الآن:";

                if (!matchedDocs.Any())
                {
                    matchedDocs = activeDoctors.Take(2).Select(d => new
                    {
                        d.DoctorId,
                        d.FullName,
                        d.SpecializationName,
                        d.ConsultationFee,
                        d.YearsOfExperience,
                        bookUrl = Url.Action("Details", "Doctors", new { id = d.DoctorId })
                    }).ToList();
                }

                return Json(new
                {
                    reply = $"{r.Reply}\n\n{extraNote}",
                    diagnosisTitle = tailoredDiagnosis,
                    specialization = specName,
                    advice = r.Advice,
                    disclaimer = "تنبيه: هذا التقييم استرشادي مبدئي ولا يغني عن الكشف الطبي المباشر.",
                    isEmergency = false,
                    canBook,
                    doctors = matchedDocs
                });
            }

            // 3. Direct Specialization Name Match (including Admin-added custom specialties)
            var directSpec = allSpecs.FirstOrDefault(s =>
                NormalizeArabic(s.Name).Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Any(w => w.Length >= 3 && text.Contains(w)));

            if (directSpec != null)
            {
                var specDocs = activeDoctors
                    .Where(d => string.Equals(d.SpecializationName, directSpec.Name, StringComparison.OrdinalIgnoreCase))
                    .Take(3)
                    .Select(d => new
                    {
                        d.DoctorId,
                        d.FullName,
                        d.SpecializationName,
                        d.ConsultationFee,
                        d.YearsOfExperience,
                        bookUrl = Url.Action("Details", "Doctors", new { id = d.DoctorId })
                    }).ToList();

                return Json(new
                {
                    reply = specDocs.Any()
                        ? $"بالتأكيد! إليك الأطباء المتاحون حالياً في تخصص ({directSpec.Name}):"
                        : $"يتوفر لدينا تخصص ({directSpec.Name})، ويمكنك متابعة جدول الأطباء المتاحين قريباً.",
                    diagnosisTitle = $"تخصص: {directSpec.Name}",
                    specialization = directSpec.Name,
                    advice = directSpec.Description ?? "يمكنك الضغط على الطبيب لاختيار الموعد المناسب وحجزه مباشرة.",
                    disclaimer = "",
                    isEmergency = false,
                    canBook,
                    doctors = specDocs
                });
            }

            // 4. Greetings / Platform Questions (Booking, Prices, Queue, Doctors)
            if (HasAny("اهلا", "مرحبا", "سلام", "ازيك", "عامل ايه", "صباح", "مساء", "هاي", "هلو"))
            {
                return Json(new
                {
                    reply = "أهلاً بك في MediCare. أنا مساعدك الطبي الذكي.\nاكتب لي الأعراض التي تشعر بها بالتفصيل (مثل: صداع ودوخة، ألم في الصدر، سخونية، حكة جلدية، ألم في الظهر أو المعدة) وسأساعدك بتقييم استرشادي مبدئي وأرشح لك الطبيب المتاح في العيادة.",
                    diagnosisTitle = "أهلاً بك في MediCare",
                    specialization = "",
                    advice = "يمكنك أيضاً اختيار أحد الأعراض السريعة بالأسفل للتجربة الفورية.",
                    disclaimer = "",
                    isEmergency = false,
                    canBook,
                    doctors = Array.Empty<object>()
                });
            }

            if (HasAny("احجز", "حجز", "سعر", "كشف", "دكتور", "دكاتره", "اطباء", "مواعيد", "طابور", "qr"))
            {
                var topDocs = activeDoctors.Take(3).Select(d => new
                {
                    d.DoctorId,
                    d.FullName,
                    d.SpecializationName,
                    d.ConsultationFee,
                    d.YearsOfExperience,
                    bookUrl = Url.Action("Details", "Doctors", new { id = d.DoctorId })
                }).ToList();

                return Json(new
                {
                    reply = "تقدر تحجز موعدك مباشرة من خلال اختيار الطبيب المناسب أدناه، ويتم تأكيد الحجز فوراً مع رقم تذكرة في الطابور الذكي (QR) يوم الزيارة. إليك نخبة أطبائنا المتاحين الآن:",
                    diagnosisTitle = "الحجز والأطباء المتاحون",
                    specialization = "جميع التخصصات",
                    advice = "لو وصفت لي الأعراض اللي بتشعر بيها، هقدر أرشح لك التخصص والطبيب الأنسب بدقة أكبر!",
                    disclaimer = "",
                    isEmergency = false,
                    canBook,
                    doctors = topDocs
                });
            }

            // 5. Helpful Fallback asking for symptoms
            return Json(new
            {
                reply = "شكراً لتواصلك معي! عشان أقدر أساعدك بأفضل تقييم مبدئي وأرشح لك الطبيب الصح، يا ريت تكتب لي الأعراض اللي حاسس بيها (مثلاً: مكان الألم، هل فيه سخونية أو دوخة أو ضيق تنفس أو حساسية جلدية أو ألم بالمعدة أو العظام؟).",
                diagnosisTitle = "محتاج تفاصيل أكثر عن الأعراض",
                specialization = "",
                advice = "جرّب تكتب: «عندي صداع ودوخة» أو «وجع في الصدر» أو «ابني سخن» أو «حكة في الجلد».",
                disclaimer = "",
                isEmergency = false,
                canBook,
                doctors = Array.Empty<object>()
            });
        }

        private static string NormalizeArabic(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            return input.ToLowerInvariant()
                .Replace('أ', 'ا')
                .Replace('إ', 'ا')
                .Replace('آ', 'ا')
                .Replace('ة', 'ه')
                .Replace('ى', 'ي')
                .Replace('ؤ', 'و')
                .Replace('ئ', 'ي')
                .Replace("ً", "").Replace("ٌ", "").Replace("ٍ", "")
                .Replace("َ", "").Replace("ُ", "").Replace("ِ", "")
                .Replace("ّ", "").Replace("ْ", "");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
