using System;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace FeSekty.Universities;

/// <summary>Seeds the first universities and their e-mail domains when the table is empty.</summary>
public class UniversityDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IRepository<University, Guid> _universities;
    private readonly IGuidGenerator _guidGenerator;

    public UniversityDataSeedContributor(IRepository<University, Guid> universities, IGuidGenerator guidGenerator)
    {
        _universities = universities;
        _guidGenerator = guidGenerator;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        if (await _universities.GetCountAsync() > 0)
        {
            return;
        }

        (string Name, string Code, string Domain)[] items =
        {
            ("Cairo University", "CU", "cu.edu.eg"),
            ("Ain Shams University", "ASU", "asu.edu.eg"),
            ("Al-Azhar University", "AZU", "azhar.edu.eg"),
            ("Helwan University", "HU", "helwan.edu.eg"),
            ("American University in Cairo", "AUC", "aucegypt.edu"),
            ("German University in Cairo", "GUC", "guc.edu.eg"),
            ("British University in Egypt", "BUE", "bue.edu.eg"),
            ("El Shorouk Academy", "SHA", "sha.edu.eg")
        };

        foreach (var item in items)
        {
            await _universities.InsertAsync(new University(_guidGenerator.Create(), item.Name, item.Code, item.Domain));
        }
    }
}
