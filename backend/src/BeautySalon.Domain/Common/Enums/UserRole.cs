using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeautySalon.Domain.Common.Enums
{
    public enum UserRole
    {
        Admin = 1,        // Amministratore globale di sistema
        SalonAdmin = 2,   // Amministratore / Titolare di un salone specifico
        Operator = 3,     // Staff / Operatore
        Customer = 4      // Cliente finale
    }
}
