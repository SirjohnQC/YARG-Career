using NUnit.Framework;

namespace YARG.Career.UnitTests
{
    public class CareerVersionTests
    {
        [Test]
        public void Label_ReadsYargCareerAndVersion()
        {
            Assert.That(CareerVersion.Label, Is.EqualTo("YARG Career v0.1.1"));
        }
    }
}
