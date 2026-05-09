namespace EtlService.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using EtlService.Application.Models;
using EtlService.Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class StoreApiIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public StoreApiIntegrationTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetStores_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/stores");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateStore_ThenGetById_ReturnsStore()
    {
        var storeId = $"test-{Guid.NewGuid():N}"[..20];
        var request = new CreateStoreRequest
        {
            StoreId = storeId,
            StoreName = "Test Store",
            Timezone = "UTC"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/stores", request);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var getResponse = await _client.GetAsync($"/api/stores/{storeId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var store = await getResponse.Content.ReadFromJsonAsync<Store>();
        store!.StoreName.Should().Be("Test Store");
    }

    [Fact]
    public async Task UpdateStore_ReturnsUpdatedStore()
    {
        var storeId = $"upd-{Guid.NewGuid():N}"[..20];
        await _client.PostAsJsonAsync("/api/stores", new CreateStoreRequest { StoreId = storeId, StoreName = "Original", Timezone = "UTC" });

        var updateRequest = new UpdateStoreRequest { StoreName = "Updated Store", Timezone = "America/New_York", IsActive = true };
        var updateResponse = await _client.PutAsJsonAsync($"/api/stores/{storeId}", updateRequest);

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var store = await updateResponse.Content.ReadFromJsonAsync<Store>();
        store!.StoreName.Should().Be("Updated Store");
    }

    [Fact]
    public async Task GetStore_NotFound_Returns404()
    {
        var response = await _client.GetAsync("/api/stores/nonexistent-store-id");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
