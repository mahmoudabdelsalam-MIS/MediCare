using System.Text.Json;

namespace MediCare.Services
{
    public class SiteNotificationItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string TargetRole { get; set; } = "All"; // All | Patient | Doctor | Receptionist
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class PartnerClinicItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = string.Empty;
        public string Tag { get; set; } = string.Empty;
        public string Icon { get; set; } = "building-2";
    }

    public class FaqItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
    }

    public class TestimonialItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Tag { get; set; } = string.Empty;
        public string Rating { get; set; } = "5.0";
        public string Quote { get; set; } = string.Empty;
    }

    public class SiteContentData
    {
        public List<SiteNotificationItem> Notifications { get; set; } = new();
        public List<PartnerClinicItem> Partners { get; set; } = new();
        public List<FaqItem> Faqs { get; set; } = new();
        public List<TestimonialItem> Testimonials { get; set; } = new();
    }

    public class SiteContentService
    {
        private readonly string _filePath;
        private readonly object _lock = new();
        private SiteContentData? _cache;
        private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

        public SiteContentService(IWebHostEnvironment env)
        {
            var dataDir = Path.Combine(env.ContentRootPath, "App_Data");
            Directory.CreateDirectory(dataDir);
            _filePath = Path.Combine(dataDir, "site-content.json");
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            lock (_lock)
            {
                if (File.Exists(_filePath)) return;
                var defaults = new SiteContentData
                {
                    Notifications = new List<SiteNotificationItem>
                    {
                        new() { Title = "أهلاً بك في MediCare", Message = "يمكنك حجز مواعيدك ومتابعة دورك في الطابور الذكي بسهولة تامة.", TargetRole = "Patient", CreatedAt = DateTime.Now.AddHours(-2) },
                        new() { Title = "تحديث جدول العيادات", Message = "يرجى مراجعة مواعيد العمل الأسبوعية وتأكيد الحضور للمرضى.", TargetRole = "Doctor", CreatedAt = DateTime.Now.AddHours(-1) },
                        new() { Title = "تنبيه الطابور الذكي", Message = "خدمة تسجيل الوصول السريع بـ QR Code مفعلة بجميع العيادات اليوم.", TargetRole = "All", CreatedAt = DateTime.Now.AddMinutes(-30) }
                    },
                    Partners = new List<PartnerClinicItem>
                    {
                        new() { Name = "مركز النخبة للقلب والقسطرة", Tag = "شريك طبي معتمد", Icon = "heart-pulse" },
                        new() { Name = "عيادات دار الشفاء التخصصية", Tag = "فرع المهندسين والتجمع", Icon = "building-2" },
                        new() { Name = "مركز الرواد لجراحة العظام والمفاصل", Tag = "تأهيل ومناظير", Icon = "bone" },
                        new() { Name = "مختبرات ألفا كير للتحاليل الطبية", Tag = "ربط رقمي للتحاليل", Icon = "activity" },
                        new() { Name = "مركز النور لطب الأطفال وحديثي الولادة", Tag = "رعاية متكاملة", Icon = "baby" },
                        new() { Name = "عيادات ديرما لايف للجلدية والليزر", Tag = "تجميل وعلاج ضوئي", Icon = "sparkles" }
                    },
                    Faqs = new List<FaqItem>
                    {
                        new() { Question = "كيف يمنع النظام مشكلة الحجز المزدوج لنفس الموعد؟", Answer = "يتحقق النظام تلقائياً من توفر الموعد في اللحظة نفسها قبل تأكيد الحجز، فلا يمكن لمريضين حجز نفس الوقت عند نفس الطبيب." },
                        new() { Question = "كيف يعمل الطابور الافتراضي بـ QR Code؟ وهل يظهر اسمي على الشاشة؟", Answer = "عند تسجيل حضورك تحصل على رقم تذكرة خاص بك (مثل Q-001). شاشة صالة الانتظار تعرض أرقام التذاكر فقط حفاظاً على خصوصيتك الكاملة." },
                        new() { Question = "ما الفرق بين الروشتة الطبية والخطة العلاجية داخل حسابي؟", Answer = "الروشتة تضم الأدوية والجرعات وهي جاهزة للطباعة، بينما الخطة العلاجية تشمل برنامج المتابعة ومواعيد المراجعة التي يحددها طبيبك." },
                        new() { Question = "هل يمكنني تعديل بياناتي الشخصية بعد إنشاء الحساب؟", Answer = "نعم، يمكنك الدخول إلى صفحة الملف الشخصي والضغط على زر تعديل البيانات لتحديث رقم الهاتف أو العنوان أو رقم الطوارئ في أي وقت." }
                    },
                    Testimonials = new List<TestimonialItem>
                    {
                        new() { Name = "أ. سامح عبد الفتاح", Role = "مريض بعيادة القلب والأوعية", Tag = "تجربة الطابور الذكي QR", Rating = "5.0", Quote = "أول مرة أدخل عيادة وأنا عارف بالضبط قدامي كام مريض ووقت الانتظار التقريبي من موبايلي بعد مسح الـ QR Code بدون زحمة أو توتر." },
                        new() { Name = "م. نهى الكيلاني", Role = "والدة طفل بعيادة الأطفال", Tag = "الروشتة والخطة العلاجية", Rating = "5.0", Quote = "فكرة الخطة العلاجية المكتوبة والروشتة الرقمية ممتازة جداً! بقيت عارفة مواعيد الدواء والتحاليل المطلوبة لطفلي خطوة بخطوة." },
                        new() { Name = "م. زياد الشامي", Role = "مريض بعيادة جراحة العظام", Tag = "سرعة الحجز والخصوصية", Rating = "4.9", Quote = "حجزت موعدي في أقل من دقيقة، وشاشة صالة الانتظار كانت بتعرض رقم تذكرتي بس بدون اسمي وده قمة الاحترام لخصوصية المريض." }
                    }
                };
                SaveUnsafe(defaults);
            }
        }

        private SiteContentData LoadUnsafe()
        {
            if (_cache != null) return _cache;
            EnsureInitialized();
            try
            {
                var json = File.ReadAllText(_filePath);
                _cache = JsonSerializer.Deserialize<SiteContentData>(json) ?? new SiteContentData();
                return _cache;
            }
            catch
            {
                _cache = new SiteContentData();
                return _cache;
            }
        }

        private void SaveUnsafe(SiteContentData data)
        {
            _cache = data;
            File.WriteAllText(_filePath, JsonSerializer.Serialize(data, JsonOpts));
        }

        public SiteContentData GetAll()
        {
            lock (_lock) { return LoadUnsafe(); }
        }

        public List<SiteNotificationItem> GetNotificationsForRole(string? role)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                    return data.Notifications.OrderByDescending(n => n.CreatedAt).Take(15).ToList();

                return data.Notifications
                    .Where(n => string.Equals(n.TargetRole, "All", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(n.TargetRole, role, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(10)
                    .ToList();
            }
        }

        public void AddNotification(string title, string message, string targetRole)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                data.Notifications.Insert(0, new SiteNotificationItem
                {
                    Title = title.Trim(),
                    Message = message.Trim(),
                    TargetRole = string.IsNullOrWhiteSpace(targetRole) ? "All" : targetRole,
                    CreatedAt = DateTime.Now
                });
                SaveUnsafe(data);
            }
        }

        public void DeleteNotification(string id)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                data.Notifications.RemoveAll(n => n.Id == id);
                SaveUnsafe(data);
            }
        }

        public void SavePartner(string? id, string name, string tag, string icon)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                var existing = !string.IsNullOrEmpty(id) ? data.Partners.FirstOrDefault(p => p.Id == id) : null;
                if (existing != null)
                {
                    existing.Name = name.Trim();
                    existing.Tag = tag.Trim();
                    existing.Icon = string.IsNullOrWhiteSpace(icon) ? "building-2" : icon;
                }
                else
                {
                    data.Partners.Add(new PartnerClinicItem
                    {
                        Name = name.Trim(),
                        Tag = tag.Trim(),
                        Icon = string.IsNullOrWhiteSpace(icon) ? "building-2" : icon
                    });
                }
                SaveUnsafe(data);
            }
        }

        public void DeletePartner(string id)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                data.Partners.RemoveAll(p => p.Id == id);
                SaveUnsafe(data);
            }
        }

        public void SaveFaq(string? id, string question, string answer)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                var existing = !string.IsNullOrEmpty(id) ? data.Faqs.FirstOrDefault(f => f.Id == id) : null;
                if (existing != null)
                {
                    existing.Question = question.Trim();
                    existing.Answer = answer.Trim();
                }
                else
                {
                    data.Faqs.Add(new FaqItem { Question = question.Trim(), Answer = answer.Trim() });
                }
                SaveUnsafe(data);
            }
        }

        public void DeleteFaq(string id)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                data.Faqs.RemoveAll(f => f.Id == id);
                SaveUnsafe(data);
            }
        }

        public void SaveTestimonial(string? id, string name, string role, string tag, string rating, string quote)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                var existing = !string.IsNullOrEmpty(id) ? data.Testimonials.FirstOrDefault(t => t.Id == id) : null;
                if (existing != null)
                {
                    existing.Name = name.Trim();
                    existing.Role = role.Trim();
                    existing.Tag = tag.Trim();
                    existing.Rating = string.IsNullOrWhiteSpace(rating) ? "5.0" : rating;
                    existing.Quote = quote.Trim();
                }
                else
                {
                    data.Testimonials.Add(new TestimonialItem
                    {
                        Name = name.Trim(),
                        Role = role.Trim(),
                        Tag = tag.Trim(),
                        Rating = string.IsNullOrWhiteSpace(rating) ? "5.0" : rating,
                        Quote = quote.Trim()
                    });
                }
                SaveUnsafe(data);
            }
        }

        public void DeleteTestimonial(string id)
        {
            lock (_lock)
            {
                var data = LoadUnsafe();
                data.Testimonials.RemoveAll(t => t.Id == id);
                SaveUnsafe(data);
            }
        }
    }
}
