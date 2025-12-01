using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RecruitmentOfficeSystem
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            //Application.Run(new manageworkerform());
            //Application.Run(new manageclintform());
            //Application.Run(new managerepresentativespage());
            //Application.Run(new AddJobForm());
            //Application.Run(new AddNationalityForm());
            //Application.Run(new contractsform());
            //Application.Run(new arrivemanageform());
            //Application.Run(new Form8());
            //Application.Run(new Form9());
            Application.Run(new Login());
            //Application.Run(new ReportsForm());
            //Application.Run(new HomeScreen());
            //Application.Run(new Form10());
            //Application.Run(new FormSetting());
            ArrivalNotifier notifier = new ArrivalNotifier();






        }
    }
}
