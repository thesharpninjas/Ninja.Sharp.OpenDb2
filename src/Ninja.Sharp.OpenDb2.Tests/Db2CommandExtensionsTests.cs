// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Moq;
using OpenDb2.Enums;
using OpenDb2.Interfaces;

namespace Ninja.Sharp.OpenDb2.Tests
{
    public class Db2CommandExtensionsTests
    {
        [Fact]
        public void AddParam_With_Precision_Should_Delegate_To_IDb2PrecisionCommand()
        {
            var command = new Mock<IDb2Command>();
            var precision = command.As<IDb2PrecisionCommand>();

            command.Object.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m);

            precision.Verify(p => p.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m), Times.Once);
        }

        [Fact]
        public void AddParam_With_Precision_Should_Throw_NotSupportedException_When_Capability_Is_Missing()
        {
            var command = new Mock<IDb2Command>();

            Assert.Throws<NotSupportedException>(() =>
                command.Object.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m));
        }

        [Fact]
        public void AddParam_With_Precision_Should_Throw_ArgumentNullException_When_Command_Is_Null()
        {
            IDb2Command? command = null;

            Assert.Throws<ArgumentNullException>(() =>
                command!.AddParam("AMOUNT", Db2Type.Decimal, 10, 2, 12.34m));
        }
    }
}
