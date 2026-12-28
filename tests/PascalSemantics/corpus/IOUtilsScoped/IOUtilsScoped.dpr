program IOUtilsScoped;
{ System.IOUtils' enumerations are scoped, as Delphi 13's (TO-DO-PAS "Native Pascal: System.IOUtils' Enumerations
  Scoped"): a member is named through its type, and not bare; a bare name that System.SysUtils or System.Classes
  declares too (faDirectory, faReadOnly, fmCreate) is their constant, which System.IOUtils' member does not hide.
  Delphi's dcc64 37.0 reports the same errors at the same lines. }

uses
  System.SysUtils, System.Classes, System.IOUtils;

var
  Option: TSearchOption;
  Attributes: TFileAttributes;
  Mode: TFileMode;
  Access: TFileAccess;
  Share: TFileShare;
  Prefix: TPathPrefixType;
  Casing: TMatchCasing;
  Bits: Integer;
begin
  Option := TSearchOption.soAllDirectories;
  Attributes := [TFileAttribute.faReadOnly, TFileAttribute.faDirectory];
  Mode := TFileMode.fmCreate;
  Access := TFileAccess.faReadWrite;
  Share := TFileShare.fsRead;
  Prefix := TPathPrefixType.pptExtended;
  Casing := TMatchCasing.mcCaseSensitive;
  Bits := faDirectory or faReadOnly or fmCreate;
  Option := soAllDirectories;
  Attributes := [faSystem];
  Mode := fmCreateNew;
  Access := faReadWrite;
  Share := fsRead;
  Prefix := pptExtended;
  Casing := mcCaseInsensitive;
end.
