//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
#if NETSTANDARD2_0
#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable S2094 // Classes should not be empty

namespace System.Diagnostics.CodeAnalysis;

/// <summary>Specifies that null is allowed as an input even if the corresponding type disallows it.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property)]
internal sealed class AllowNullAttribute : Attribute;

/// <summary>Specifies that null is disallowed as an input even if the corresponding type allows it.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property)]
internal sealed class DisallowNullAttribute : Attribute;

/// <summary>Specifies that an output may be null even if the corresponding type disallows it.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue)]
internal sealed class MaybeNullAttribute : Attribute;

/// <summary>Specifies that an output will not be null even if the corresponding type allows it.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue)]
internal sealed class NotNullAttribute : Attribute;

/// <summary>Specifies that when a method returns the specified value, the parameter may be null.</summary>
/// <remarks>Initializes a new instance of the <see cref="MaybeNullWhenAttribute"/> class.</remarks>
/// <param name="returnValue">The return value condition.</param>
[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class MaybeNullWhenAttribute(bool returnValue) : Attribute {

    /// <summary>Gets the return value condition.</summary>
    public bool ReturnValue { get; } = returnValue;
}

/// <summary>Specifies that when a method returns the specified value, the parameter will not be null.</summary>
/// <remarks>Initializes a new instance of the <see cref="NotNullWhenAttribute"/> class.</remarks>
/// <param name="returnValue">The return value condition.</param>
[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class NotNullWhenAttribute(bool returnValue) : Attribute {

    /// <summary>Gets the return value condition.</summary>
    public bool ReturnValue { get; } = returnValue;
}

/// <summary>Specifies that the output will be non-null if the named parameter is non-null.</summary>
/// <remarks>Initializes a new instance of the <see cref="NotNullIfNotNullAttribute"/> class.</remarks>
/// <param name="parameterName">The associated parameter name.</param>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue, AllowMultiple = true)]
internal sealed class NotNullIfNotNullAttribute(string parameterName) : Attribute {

    /// <summary>Gets the associated parameter name.</summary>
    public string ParameterName { get; } = parameterName;
}

/// <summary>Specifies that a method does not return.</summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
internal sealed class DoesNotReturnAttribute : Attribute;

/// <summary>Specifies that the method will not return if the associated Boolean parameter is passed the specified value.</summary>
/// <remarks>Initializes a new instance of the <see cref="DoesNotReturnIfAttribute"/> class.</remarks>
/// <param name="parameterValue">The parameter condition.</param>
[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class DoesNotReturnIfAttribute(bool parameterValue) : Attribute {

    /// <summary>Gets the parameter condition.</summary>
    public bool ParameterValue { get; } = parameterValue;
}

/// <summary>Specifies that the method or property will ensure that the listed members have non-null values.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
internal sealed class MemberNotNullAttribute : Attribute {
    /// <summary>Initializes a new instance of the <see cref="MemberNotNullAttribute"/> class.</summary>
    /// <param name="member">A member name.</param>
    public MemberNotNullAttribute(string member) => Members = [member];

    /// <summary>Initializes a new instance of the <see cref="MemberNotNullAttribute"/> class.</summary>
    /// <param name="members">Member names.</param>
    public MemberNotNullAttribute(params string[] members) => Members = members;

    /// <summary>Gets the member names.</summary>
    public string[] Members { get; }
}

/// <summary>Specifies that the method or property will ensure that the listed members have non-null values when returning the specified value.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
internal sealed class MemberNotNullWhenAttribute : Attribute {
    /// <summary>Initializes a new instance of the <see cref="MemberNotNullWhenAttribute"/> class.</summary>
    /// <param name="returnValue">The return value condition.</param>
    /// <param name="member">A member name.</param>
    public MemberNotNullWhenAttribute(bool returnValue, string member) {
        ReturnValue = returnValue;
        Members = [member];
    }

    /// <summary>Initializes a new instance of the <see cref="MemberNotNullWhenAttribute"/> class.</summary>
    /// <param name="returnValue">The return value condition.</param>
    /// <param name="members">Member names.</param>
    public MemberNotNullWhenAttribute(bool returnValue, params string[] members) {
        ReturnValue = returnValue;
        Members = members;
    }

    /// <summary>Gets the return value condition.</summary>
    public bool ReturnValue { get; }

    /// <summary>Gets the member names.</summary>
    public string[] Members { get; }
}
#pragma warning restore S2094, IDE0130
#endif
