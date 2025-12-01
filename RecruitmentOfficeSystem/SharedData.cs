using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RecruitmentOfficeSystem
{
    //internal class SharedData
    //{
    //}

    public static class SharedData
    {
        public static DataTable FilteredContractsData { get; set; }
        public static DataTable FilteredArrivalsData { get; set; }
        public static DataTable FilteredPaymentsData { get; set; }
        public static DataTable FilteredRepresentativesData { get; set; }
        public static DataTable FilteredClientsData { get; set; }
        public static DataTable FilteredWorkersData { get; set; }
        public static DataTable FilteredBondsData { get; set; }



    }
}
