using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Services.Interfaces
{
    public interface IService<Key, T, TFilter, TUpdate>
    {
        public List<T> GetByFilter(TFilter? filter);
        public T? GetById(Key key);
        public T Create(T dto);
        public bool Update(Key key, T dto, TUpdate upDto);
        public bool Delete(Key key);
    }
}
