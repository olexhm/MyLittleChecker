using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Repositories.Interfaces
{
    public interface IRepository<Key, TEntity, TFilter>
    {
        TEntity? GetById(int id);
        List<TEntity> GetByFilter(TFilter filter);
        TEntity Create(TEntity entity);
        bool Update(Key key, TEntity entity);
        bool Delete(Key key);
    }
}
