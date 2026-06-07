using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IPMS.Core.Interfaces
{
    public interface ICommand
    {
        string Label { get; }
        void Execute();
    }
}
