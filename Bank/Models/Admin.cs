namespace Bank.Models;

/// <summary>The bank administrator. Not stored in a file; the credentials are defined in code.</summary>
public class Admin
{
    /// <summary>The reserved username of the administrator.</summary>
    public const string DefaultUsername = "admin";

    public string Username => DefaultUsername;
    public string FullName => "ადმინისტრატორი";
}