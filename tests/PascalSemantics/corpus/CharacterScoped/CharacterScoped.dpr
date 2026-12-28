program CharacterScoped;
{ System.Character's TUnicodeCategory is scoped, as Delphi 13's (TO-DO-PAS "Native Pascal: TUnicodeCategory's Members
  Named With Their Type, as dcc64"): a member is named through its type, and not bare, nor through its unit alone; a
  bare name is reported once. Delphi's dcc64 37.0 reports the same errors at the same lines. }

uses
  System.Character;

var
  Category: TUnicodeCategory;
  Categories: set of TUnicodeCategory;
  Same: Boolean;
  I: Integer;
begin
  Category := TUnicodeCategory.ucOtherSymbol;
  Categories := [TUnicodeCategory.ucControl, TUnicodeCategory.ucFormat];
  Same := 'a'.GetUnicodeCategory = TUnicodeCategory.ucLowercaseLetter;
  case Category of
    TUnicodeCategory.ucSpaceSeparator: Same := False;
  end;
  I := Ord(High(TUnicodeCategory));
  Category := ucOtherSymbol;
  Categories := [ucControl];
  I := Ord(ucMathSymbol);
  Category := System.Character.ucUnassigned;
  case Category of
    ucSpaceSeparator: Same := False;
  end;
  Category := TUnicodeCategory(ucOtherSymbol);
  for Category := ucControl to TUnicodeCategory.ucFormat do
    Same := True;
end.
