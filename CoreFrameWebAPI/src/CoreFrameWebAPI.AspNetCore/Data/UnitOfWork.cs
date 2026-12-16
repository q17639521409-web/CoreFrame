using CoreFrameWebAPI.Abstractions;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CoreFrameWebAPI.AspNetCore
{
    /// <summary>
    /// 工作单元：包装 <see cref="ISqlSugarClient"/> 事务，并在提交前派发聚合根领域事件。
    /// 提交顺序固定为「派发事件 → 全部成功 → 提交事务」，任一处理器异常即回滚并上抛。
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ISqlSugarClient _sqlSugarClient;
        private readonly ILocalEventBus _eventBus;
        private readonly List<IAggregateRoot> _staged = new();
        private bool _dispatching;

        /// <summary>由 Autofac 注入（领域事件派发可用）。</summary>
        public UnitOfWork(ISqlSugarClient sqlSugarClient, ILocalEventBus eventBus)
        {
            _sqlSugarClient = sqlSugarClient;
            _eventBus = eventBus;
        }

        /// <summary>
        /// 兼容手工构造（无事件总线）。此类实例调用 <see cref="Stage"/> 后再提交会抛异常，
        /// 避免领域事件被静默丢弃。
        /// </summary>
        public UnitOfWork(ISqlSugarClient sqlSugarClient)
            : this(sqlSugarClient, null)
        {
        }

        /// <inheritdoc />
        public SqlSugarClient GetDbClient()
        {
            return _sqlSugarClient as SqlSugarClient;
        }

        /// <inheritdoc />
        public void BeginTran()
        {
            GetDbClient().BeginTran();
        }

        /// <inheritdoc />
        public void CommitTran()
        {
            CommitTranAsync().GetAwaiter().GetResult();
        }

        /// <inheritdoc />
        public async Task CommitTranAsync()
        {
            if (_eventBus == null && _staged.Count > 0)
            {
                throw new InvalidOperationException(
                    "当前工作单元未注入 ILocalEventBus（可能由无参构造手工创建），已登记领域事件无法派发。请改用依赖注入获得 UnitOfWork。");
            }

            _dispatching = true;
            try
            {
                // 先派发：处理器与业务共用同一 SqlSugarClient，写库在同一事务内
                foreach (var aggregate in _staged.ToList())
                {
                    foreach (var @event in aggregate.DomainEvents.ToList())
                    {
                        // 非泛型重载：按运行时类型解析，且固定 FailFast
                        await _eventBus.PublishAsync(@event);
                    }
                }

                GetDbClient().CommitTran();

                foreach (var aggregate in _staged)
                {
                    aggregate.ClearDomainEvents();
                }

                _staged.Clear();
            }
            catch
            {
                // 事务已开启才回滚；未开启（或已随异常回滚）时 RollbackTran 抛出的异常不能盖住原始异常
                try
                {
                    GetDbClient().RollbackTran();
                }
                catch (Exception rollbackException)
                {
                    LogHelper.WriteErrorLog("UnitOfWork", "RollbackTran", rollbackException);
                }

                throw;
            }
            finally
            {
                _dispatching = false;
            }
        }

        /// <inheritdoc />
        public void Stage(IAggregateRoot aggregate)
        {
            if (aggregate == null)
            {
                throw new ArgumentNullException(nameof(aggregate));
            }

            if (_dispatching)
            {
                throw new InvalidOperationException("领域事件派发过程中禁止再 Stage 聚合根（会导致事件集合被修改）。");
            }

            if (!_staged.Contains(aggregate))
            {
                _staged.Add(aggregate);
            }
        }

        /// <inheritdoc />
        public void RollbackTran()
        {
            GetDbClient().RollbackTran();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            GetDbClient().Dispose();
        }
    }
}