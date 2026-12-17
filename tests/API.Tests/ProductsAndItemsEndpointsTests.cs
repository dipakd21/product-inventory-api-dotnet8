using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Common;
using Application.DTOs.Auth;
using Application.DTOs.Items;
using Application.DTOs.Products;
using FluentAssertions;
using Xunit;

namespace API.Tests;

public class ProductsAndItemsEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ProductsAndItemsEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> AuthenticateAsync(HttpClient client, string username, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            UsernameOrEmail = username,
            Password = password
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return body!.Data!.AccessToken;
    }

    [Fact]
    public async Task GetProducts_WithoutToken_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/products");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProductAndItemCrudLifecycle_ShouldWorkAndEnforceRbac()
    {
        var client = _factory.CreateClient();
        var userToken = await AuthenticateAsync(client, "standarduser", "User@123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);

        // 1. Create Product with nested Item
        var createResponse = await client.PostAsJsonAsync("/api/v1/products", new CreateProductDto
        {
            ProductName = "Standing Desk Pro",
            Items = new List<CreateProductItemDto> { new() { Quantity = 10 } }
        });
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;
        created.ProductName.Should().Be("Standing Desk Pro");
        created.CreatedBy.Should().Be("standarduser");
        created.Items.Should().ContainSingle(i => i.Quantity == 10);

        // 2. Get Product by ID
        var getResponse = await client.GetAsync($"/api/v1/products/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 3. Update Product
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/products/{created.Id}", new UpdateProductDto
        {
            ProductName = "Standing Desk Ultra"
        });
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = (await updateResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;
        updated.ProductName.Should().Be("Standing Desk Ultra");
        updated.ModifiedBy.Should().Be("standarduser");

        // 4. Add Item via nested /products/{productId}/items endpoint
        var addItemResponse = await client.PostAsJsonAsync($"/api/v1/products/{created.Id}/items", new CreateProductItemDto
        {
            Quantity = 25
        });
        addItemResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdItem = (await addItemResponse.Content.ReadFromJsonAsync<ApiResponse<ItemDto>>())!.Data!;

        // 5. Get Product Items
        var productItemsResponse = await client.GetAsync($"/api/v1/products/{created.Id}/items");
        productItemsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var productItems = (await productItemsResponse.Content.ReadFromJsonAsync<ApiResponse<PagedResult<ItemDto>>>())!.Data!;
        productItems.TotalCount.Should().Be(2);

        // 6. Update Item via /items/{id}
        var updateItemResponse = await client.PutAsJsonAsync($"/api/v1/items/{createdItem.Id}", new UpdateItemDto
        {
            ProductId = created.Id,
            Quantity = 40
        });
        updateItemResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 7. Validation Error check (400)
        var invalidResponse = await client.PostAsJsonAsync("/api/v1/products", new CreateProductDto { ProductName = "" });
        invalidResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await invalidResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        error!.Errors.Should().ContainKey("ProductName");

        // 8. Standard user cannot DELETE (403 Forbidden)
        var forbiddenDelete = await client.DeleteAsync($"/api/v1/products/{created.Id}");
        forbiddenDelete.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 9. Admin can DELETE Item and Product (204 NoContent)
        var adminToken = await AuthenticateAsync(client, "admin", "Admin@123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var deleteItemResponse = await client.DeleteAsync($"/api/v1/items/{createdItem.Id}");
        deleteItemResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deleteProductResponse = await client.DeleteAsync($"/api/v1/products/{created.Id}");
        deleteProductResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getDeleted = await client.GetAsync($"/api/v1/products/{created.Id}");
        getDeleted.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
