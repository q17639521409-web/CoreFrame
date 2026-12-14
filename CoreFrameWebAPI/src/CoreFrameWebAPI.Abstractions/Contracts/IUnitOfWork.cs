using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreFrameWebAPI.Abstractions
{
    public interface IUnitOfWork
    {
        SqlSugarClient GetDbClient();

        void BeginTran();

        /// <summary>
        /// 提交事务。提交前会先派发通过 <see cref="Stage"/> 登记的聚合根领域事件，
        /// 全部成功后才真正提交；任一处理器失败则回滚并上抛异常。
        /// 新代码请使用 <see cref="CommitTranAsync"/>。
        /// </summary>
        void CommitTran();

        /// <summary>
        /// 异步提交：先按序派发领域事件，全部成功再提交事务，最后清空聚合根事件。
        /// </summary>
        Task CommitTranAsync();

        /// <summary>
        /// 登记待派发领域事件的聚合根。派发过程中拒绝再次登记（抛 <see cref="InvalidOperationException"/>）。
        /// </summary>
        void Stage(IAggregateRoot aggregate);

        void RollbackTran();

        void Dispose();
    }
}