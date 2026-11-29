using FatStacks.Core.Securities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FatStacks.Tests.Securities;

[TestClass]
public class SecurityValidationTests
{
    [TestMethod]
    public void QuantitiesUseDeclaredScaleAndStorageRange()
    {
        for (byte scale = 0; scale <= 8; scale++)
        {
            var unit = 1m;
            for (int i = 0; i < scale; i++)
                unit /= 10;
            Assert.IsTrue(SecurityValidation.ValidQuantity(unit, scale));
            Assert.IsFalse(SecurityValidation.ValidQuantity(unit / 10, scale));
        }
        Assert.IsTrue(SecurityValidation.ValidQuantity(9999999999.99999999m, 8));
        Assert.IsFalse(SecurityValidation.ValidQuantity(10000000000m, 8));
        Assert.IsFalse(SecurityValidation.ValidQuantity(0, 8));
        Assert.IsFalse(SecurityValidation.ValidQuantity(1, 9));
    }
}
