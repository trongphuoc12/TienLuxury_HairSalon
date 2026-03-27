using MongoDB.Driver;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TienLuxury.Models;
using TienLuxury.ViewModels;

namespace TienLuxury.Services
{
    public class VoucherService : IVoucherService
    {
        private readonly IMongoCollection<Voucher> _voucherCollection;

        public VoucherService(IMongoDatabase database)
        {
            _voucherCollection = database.GetCollection<Voucher>("voucher");
        }

        public async Task<List<Voucher>> GetAllVouchers()
        {
            return await _voucherCollection
                .Find(Builders<Voucher>.Filter.Empty)
                .SortByDescending(v => v.Id)
                .ToListAsync();
        }

        public async Task<Voucher> GetVoucherById(string id)
        {
            if (!ObjectId.TryParse(id, out ObjectId objId))
                return null;

            return await _voucherCollection
                .Find(v => v.Id == objId)
                .FirstOrDefaultAsync();
        }

        public async Task CreateVoucher(Voucher voucher)
        {
            await _voucherCollection.InsertOneAsync(voucher);
        }

        public async Task UpdateVoucher(Voucher voucher)
        {
            await _voucherCollection.ReplaceOneAsync(
                v => v.Id == voucher.Id,
                voucher
            );
        }

        public async Task DeleteVoucher(string id)
        {
            if (!ObjectId.TryParse(id, out ObjectId objId))
                return;

            await _voucherCollection.DeleteOneAsync(v => v.Id == objId);
        }

        public async Task<Voucher> GetVoucherByCodeAsync(string code)
        {
            return await _voucherCollection
                .Find(v => v.Code == code && v.IsActive == true) 
                .SortByDescending(v => v.Id) 
                .FirstOrDefaultAsync();
        }

        public async Task<List<VoucherViewModel>> GetVouchersForUserAsync(string userId)
        {
            var nowUtc = DateTime.UtcNow; // Dùng Utc để khớp với MongoDB

            var filter = Builders<Voucher>.Filter.And(
            Builders<Voucher>.Filter.Eq(v => v.IsActive, true),
            Builders<Voucher>.Filter.Lte(v => v.StartDate, nowUtc),
            Builders<Voucher>.Filter.Gte(v => v.EndDate, nowUtc),
            Builders<Voucher>.Filter.Where(v => v.UsedCount < v.Quantity)
        );

        var vouchers = await _voucherCollection.Find(filter).ToListAsync();

        return vouchers.Select(v => new VoucherViewModel
        {
            Code = v.Code,
            Description = v.Description,
            DiscountType = v.DiscountType,
            Value = v.Value,
            MinOrderAmount = v.MinOrderAmount,
            MaxDiscountAmount = v.MaxDiscountAmount,
            EndDate = v.EndDate,
            IsUsed = v.UsedByUserIds != null && v.UsedByUserIds.Contains(userId)
        }).ToList();
    }

        public async Task<decimal> ApplyVoucherAsync(string code, string userId, decimal orderTotal)
{
    var nowUtc = DateTime.UtcNow; 

    var voucher = await GetVoucherByCodeAsync(code);
    if (voucher == null)
        throw new Exception("Voucher không tồn tại.");

    if (!voucher.IsActive)
        throw new Exception("Voucher đang bị khóa.");
    if (nowUtc < voucher.StartDate)
        throw new Exception("Voucher chưa đến thời gian bắt đầu.");
    if (nowUtc > voucher.EndDate)
        throw new Exception("Voucher đã hết hạn.");

    if (orderTotal < voucher.MinOrderAmount)
        throw new Exception($"Đơn hàng tối thiểu {voucher.MinOrderAmount:N0}đ.");

    if (voucher.UsedByUserIds != null && voucher.UsedByUserIds.Contains(userId))
        throw new Exception("Bạn đã sử dụng voucher này rồi.");
    decimal discount = (voucher.DiscountType == "FIXED") 
        ? voucher.Value 
        : orderTotal * (voucher.Value / 100m);

    if (voucher.MaxDiscountAmount.HasValue)
        discount = Math.Min(discount, voucher.MaxDiscountAmount.Value);

    var filter = Builders<Voucher>.Filter.And(
        Builders<Voucher>.Filter.Eq(v => v.Id, voucher.Id),
        Builders<Voucher>.Filter.Lt(v => v.UsedCount, voucher.Quantity) // Chỉ cần check còn lượt là đủ
    );

    var update = Builders<Voucher>.Update
        .Inc(v => v.UsedCount, 1)
        .Push(v => v.UsedByUserIds, userId);

    var result = await _voucherCollection.UpdateOneAsync(filter, update);

    if (result.ModifiedCount == 0)
        throw new Exception("Mã giảm giá đã hết lượt sử dụng hoặc có lỗi xảy ra.");

    return discount;
}

        public async Task<bool> RollbackVoucherReserveAsync(string code, string userId)
        {
            var filter = Builders<Voucher>.Filter.Eq(v => v.Code, code);

            var update = Builders<Voucher>.Update
                .Inc(v => v.UsedCount, -1)
                .Pull(v => v.UsedByUserIds, userId);

            var result = await _voucherCollection.UpdateOneAsync(filter, update);

            return result.ModifiedCount > 0;
        }
    }
}
