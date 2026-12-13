using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreLocationMasterRepositoryTests : IDisposable
{
    private readonly WeatherScheduleDbContext dbContext;
    private readonly WeatherScheduleDbContext repositoryDbContext;
    private readonly EfCoreLocationMasterRepository repository;

    public EfCoreLocationMasterRepositoryTests(SqliteTestDatabaseFixture fixture)
    {
        var options = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;

        dbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        fixture.ResetData();
        repositoryDbContext = new WeatherScheduleDbContext(options, TimeProvider.System);
        repository = new EfCoreLocationMasterRepository(repositoryDbContext);
    }

    [Fact]
    public async Task LocationMasterRegistrationServiceで登録するとAddAsyncで場所名と緯度経度がバージョン1でテーブルに追加される()
    {
        var registrationService = new LocationMasterRegistrationService(repository);
        var coordinate = new GeoCoordinate(35.681236m, 139.767125m);

        await registrationService.RegisterAsync(new LocationName("札幌"), coordinate);

        var record = Assert.Single(dbContext.LocationMasterRecords);
        Assert.Equal("札幌", record.Name);
        Assert.Equal(35.681236m, record.Latitude);
        Assert.Equal(139.767125m, record.Longitude);
        Assert.Equal(1, record.Version);
    }

    [Fact]
    public async Task 既に登録されている場所名はContainsAsyncがtrueを返す()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京" });
        dbContext.SaveChanges();

        var result = await repository.ContainsAsync(new LocationName("東京"));

        Assert.True(result);
    }

    [Fact]
    public async Task 登録されていない場所名はContainsAsyncがfalseを返す()
    {
        var result = await repository.ContainsAsync(new LocationName("大阪"));

        Assert.False(result);
    }

    [Fact]
    public async Task LoadAsyncで取得したLocationMasterをDeleteしてSaveAsyncすると成功し場所名がテーブルから削除される()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Version = 1 });
        dbContext.SaveChanges();

        var locationMaster = await LoadSucceededAsync(new LocationMasterIdentity(new LocationName("東京"), 1));
        locationMaster.Delete();
        var result = await repository.SaveAsync(locationMaster);

        Assert.True(result is LocationMasterSaveSucceeded);
        Assert.Empty(dbContext.LocationMasterRecords);
    }

    [Fact]
    public async Task 登録されている場所名はLoadAsyncが成功し識別子と緯度経度が取得できる()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m, Version = 1 });
        dbContext.SaveChanges();

        var result = (await repository.LoadAsync(new LocationMasterIdentity(new LocationName("東京"), 1))) switch
        {
            LocationMaster value => value,
            _ => throw new Xunit.Sdk.XunitException("Expected LocationMaster result."),
        };

        Assert.Equal(new LocationMasterIdentity(new LocationName("東京"), 1), result.Identity);
        Assert.Equal(new GeoCoordinate(35.681236m, 139.767125m), result.Coordinate);
    }

    [Fact]
    public async Task 登録されていない場所名はLoadAsyncがChangedByOthersで失敗する()
    {
        var result = await repository.LoadAsync(new LocationMasterIdentity(new LocationName("大阪"), 1));

        Assert.True(result is LocationMasterLoadChangedByOthers);
    }

    [Fact]
    public async Task 指定したバージョンが実際のバージョンと異なる場合LoadAsyncはChangedByOthersで失敗する()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m, Version = 2 });
        dbContext.SaveChanges();

        var result = await repository.LoadAsync(new LocationMasterIdentity(new LocationName("東京"), 1));

        Assert.True(result is LocationMasterLoadChangedByOthers);
    }

    [Fact]
    public async Task 指定したバージョンが実際のバージョンと異なる場合SaveAsyncでのDeleteはChangedByOthersで失敗し削除されない()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m, Version = 2 });
        dbContext.SaveChanges();
        var locationMaster = LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));
        locationMaster.Delete();

        var result = await repository.SaveAsync(locationMaster);

        Assert.True(result is LocationMasterSaveChangedByOthers);
        Assert.Single(dbContext.LocationMasterRecords);
    }

    [Fact]
    public async Task 既に削除されている場合SaveAsyncでのDeleteはChangedByOthersで失敗する()
    {
        var locationMaster = LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));
        locationMaster.Delete();

        var result = await repository.SaveAsync(locationMaster);

        Assert.True(result is LocationMasterSaveChangedByOthers);
    }

    [Fact]
    public async Task LoadAsyncで取得したLocationMasterをUpdateしてSaveAsyncすると成功し緯度経度が更新されバージョンが上がる()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m, Version = 1 });
        dbContext.SaveChanges();

        var locationMaster = await LoadSucceededAsync(new LocationMasterIdentity(new LocationName("東京"), 1));
        locationMaster.Update(new GeoCoordinate(34.6864m, 135.5200m));
        var result = await repository.SaveAsync(locationMaster);

        Assert.True(result is LocationMasterSaveSucceeded);
        dbContext.ChangeTracker.Clear();
        var record = Assert.Single(dbContext.LocationMasterRecords);
        Assert.Equal(34.6864m, record.Latitude);
        Assert.Equal(135.5200m, record.Longitude);
        Assert.Equal(2, record.Version);
    }

    [Fact]
    public async Task 指定したバージョンが実際のバージョンと異なる場合SaveAsyncでのUpdateはChangedByOthersで失敗し更新されない()
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m, Version = 2 });
        dbContext.SaveChanges();
        var locationMaster = LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));
        locationMaster.Update(new GeoCoordinate(34.6864m, 135.5200m));

        var result = await repository.SaveAsync(locationMaster);

        Assert.True(result is LocationMasterSaveChangedByOthers);
        var record = Assert.Single(dbContext.LocationMasterRecords);
        Assert.Equal(35.681236m, record.Latitude);
    }

    [Fact]
    public async Task 既に削除されている場合SaveAsyncでのUpdateはChangedByOthersで失敗する()
    {
        var locationMaster = LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));
        locationMaster.Update(new GeoCoordinate(34.6864m, 135.5200m));

        var result = await repository.SaveAsync(locationMaster);

        Assert.True(result is LocationMasterSaveChangedByOthers);
        Assert.Empty(dbContext.LocationMasterRecords);
    }

    private async Task<LocationMaster> LoadSucceededAsync(LocationMasterIdentity identity)
    {
        return (await repository.LoadAsync(identity)) switch
        {
            LocationMaster value => value,
            _ => throw new Xunit.Sdk.XunitException("Expected LocationMaster result."),
        };
    }

    public void Dispose()
    {
        repositoryDbContext.Dispose();
        dbContext.Dispose();
    }
}
