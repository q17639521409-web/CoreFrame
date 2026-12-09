using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using CoreFrameWebAPI.Abstractions;
using Microsoft.AspNetCore.Http;
using CoreFrameWebAPI.Sample;

namespace CoreFrameWebAPI.Sample
{
    public interface ICodeMstrService  
    {

        #region StandardInterface
        Task<ResultModel> Get(BasicSearchModel searchModel);
        Task<ResultModel> Post(UserMstr codeMstr);
        Task<ResultModel> Put(UserMstr codeMstr);
        new Task<ResultModel> Delete(List<UserMstr> listCodeMstr);
        Task<ResultModel> DownloadTemplate();
        Task<ResultModel> Import(IFormFile file);
        Task<ResultModel> Export(BasicSearchModel searchModel);
        #endregion

        #region CustomInterface
        #endregion

    }
}
