
using System.Runtime.Serialization;
using System.ServiceModel;

namespace OrderService.Contracts;

[ServiceContract(
    Namespace = "http://scm4251.example.com/soap")]
public interface IAvailabilitySoapService
{
    [OperationContract]
    Task<AvailabilitySoapResponse> GetAvailabilityAsync(
        AvailabilitySoapRequest request);
}

[DataContract(
    Namespace = "http://scm4251.example.com/soap")]
public class AvailabilitySoapRequest
{
    [DataMember(Order = 1)]
    public string ResourceId { get; set; } = string.Empty;
}

[DataContract(
    Namespace = "http://scm4251.example.com/soap")]
public class AvailabilitySoapResponse
{
    [DataMember(Order = 1)]
    public string ResourceId { get; set; } = string.Empty;

    [DataMember(Order = 2)]
    public int TotalCapacity { get; set; }

    [DataMember(Order = 3)]
    public int RemainingCapacity { get; set; }
}
