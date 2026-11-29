using System.Linq.Expressions;

namespace MediCare.DAL.Repositories.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        // جلب كل البيانات (مع إمكانية عمل Include لجداول مرتبطة)
        Task<IEnumerable<T>> GetAllAsync(params Expression<Func<T, object>>[] includes);

        // جلب عنصر واحد بالـ Id
        Task<T?> GetByIdAsync(int id);

        // البحث بشرط معين (مثلاً هات كل المواعيد الخاصة بدكتور معين)
        Task<IEnumerable<T>> FindAsync(
            Expression<Func<T, bool>> predicate,
            params Expression<Func<T, object>>[] includes);

        // جلب أول عنصر يطابق الشرط (مثلاً البحث عن مستخدم بالإيميل)
        Task<T?> FirstOrDefaultAsync(
            Expression<Func<T, bool>> predicate,
            params Expression<Func<T, object>>[] includes);

        // إضافة، تعديل، حذف
        Task AddAsync(T entity);
        void Update(T entity);
        void Delete(T entity);
    }
}
