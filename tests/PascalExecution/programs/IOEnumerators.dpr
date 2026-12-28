program IOEnumerators;
{ System.IOUtils' enumerating listings (TO-DO-PAS "Native Pascal: System.IOUtils' Enumerating Listings"): TDirectory's
  GetFilesEnumerator, GetDirectoriesEnumerator and GetFileSystemEntriesEnumerator, each overload, over a tree of folders
  and files made for the test; when the predicate runs beside the loop's body, the order in subfolders, an enumerator
  asked for twice, Reset, the untyped IEnumerator's Current, and System's IEnumerable<T> and IEnumerator<T> implemented
  by a class of the program. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Types, System.IOUtils;

type
  TCounter = class(TInterfacedObject, IEnumerator, IEnumerator<Integer>, IEnumerable<Integer>)
  private
    FLast, FCurrent: Integer;
    function GetCurrentValue: Integer;
    function GetEnumeratorValue: IEnumerator<Integer>;
  public
    constructor Create(Last: Integer);
    function GetCurrent: TObject;
    function GetEnumerator: IEnumerator;
    function MoveNext: Boolean;
    procedure Reset;
    function IEnumerator<Integer>.GetCurrent = GetCurrentValue;
    function IEnumerable<Integer>.GetEnumerator = GetEnumeratorValue;
  end;

var
  Root: string;

constructor TCounter.Create(Last: Integer);
begin
  inherited Create;
  FLast := Last;
end;

function TCounter.GetCurrent: TObject;
begin
  Result := nil;
end;

function TCounter.GetCurrentValue: Integer;
begin
  Result := FCurrent;
end;

function TCounter.GetEnumerator: IEnumerator;
begin
  Result := Self;
end;

function TCounter.GetEnumeratorValue: IEnumerator<Integer>;
begin
  Result := Self;
end;

function TCounter.MoveNext: Boolean;
begin
  Result := FCurrent < FLast;
  if Result then Inc(FCurrent);
end;

procedure TCounter.Reset;
begin
  FCurrent := 0;
end;

function Rel(const Path: string): string;
begin
  Result := Copy(Path, Length(Root) + 2, MaxInt);
end;

procedure Make;
begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-ioenum-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(TPath.Combine(Root, 'b\inner'));
  TDirectory.CreateDirectory(TPath.Combine(Root, 'a'));
  TDirectory.CreateDirectory(TPath.Combine(Root, 'c.dir'));
  TFile.WriteAllText(TPath.Combine(Root, 'one.txt'), '1');
  TFile.WriteAllText(TPath.Combine(Root, 'Two.TXT'), '2');
  TFile.WriteAllText(TPath.Combine(Root, 'three.log'), '3');
  TFile.WriteAllText(TPath.Combine(Root, 'a\four.txt'), '4');
  TFile.WriteAllText(TPath.Combine(Root, 'b\five.txt'), '5');
  TFile.WriteAllText(TPath.Combine(Root, 'b\inner\six.txt'), '6');
end;

procedure Show(const Name: string; const Items: IEnumerable<string>);
var
  S, Line: string;
begin
  Line := '';
  for S in Items do Line := Line + ' ' + Rel(S);
  WriteLn(Name, ':', Line);
end;

procedure Overloads;
var
  OnlyTxt: TDirectory.TFilterPredicate;
begin
  OnlyTxt :=
    function(const Path: string; const SearchRec: TSearchRec): Boolean
    begin
      Result := SameText(ExtractFileExt(SearchRec.Name), '.txt');
    end;
  Show('files', TDirectory.GetFilesEnumerator(Root));
  Show('files *.txt', TDirectory.GetFilesEnumerator(Root, '*.txt'));
  Show('files all', TDirectory.GetFilesEnumerator(Root, '*', TSearchOption.soAllDirectories));
  Show('files predicate', TDirectory.GetFilesEnumerator(Root, OnlyTxt));
  Show('files pattern predicate', TDirectory.GetFilesEnumerator(Root, 't*', OnlyTxt));
  Show('files all predicate', TDirectory.GetFilesEnumerator(Root, TSearchOption.soAllDirectories, OnlyTxt));
  Show('files cased', TDirectory.GetFilesEnumerator(Root, '*.txt', TSearchOption.soAllDirectories, nil, TMatchCasing.mcCaseSensitive));
  Show('dirs', TDirectory.GetDirectoriesEnumerator(Root));
  Show('dirs b*', TDirectory.GetDirectoriesEnumerator(Root, 'b*'));
  Show('dirs all', TDirectory.GetDirectoriesEnumerator(Root, '*', TSearchOption.soAllDirectories));
  Show('dirs all predicate', TDirectory.GetDirectoriesEnumerator(Root, TSearchOption.soAllDirectories, nil));
  Show('entries', TDirectory.GetFileSystemEntriesEnumerator(Root));
  Show('entries *.dir', TDirectory.GetFileSystemEntriesEnumerator(Root, '*.dir'));
  Show('entries all', TDirectory.GetFileSystemEntriesEnumerator(Root, '*', TSearchOption.soAllDirectories, nil));
end;

procedure Lazy;
var
  Items: IEnumerable<string>;
  E: IEnumerator<string>;
  Tell: TDirectory.TFilterPredicate;
begin
  Tell :=
    function(const Path: string; const SearchRec: TSearchRec): Boolean
    begin
      WriteLn('  predicate ', SearchRec.Name);
      Result := True;
    end;
  Items := TDirectory.GetFilesEnumerator(Root, '*', TSearchOption.soAllDirectories, Tell);
  WriteLn('made');
  E := Items.GetEnumerator;
  WriteLn('enumerator');
  while E.MoveNext do
    WriteLn('  body ', Rel(E.Current));
  WriteLn('again ', E.MoveNext);
  E.Reset;
  WriteLn('after Reset ', E.MoveNext);
  E := Items.GetEnumerator;
  WriteLn('second enumerator ', E.MoveNext, ' ', Rel(E.Current));
end;

procedure Counter;
var
  I: Integer;
  Line: string;
  Items: IEnumerable<Integer>;
begin
  Items := TCounter.Create(4);
  Line := '';
  for I in Items do Line := Line + ' ' + IntToStr(I);
  WriteLn('counter', Line);
end;

procedure Refused(const Name, Path, Pattern: string);
var
  Items: IEnumerable<string>;
  S: string;
begin
  try
    Items := TDirectory.GetFilesEnumerator(Path, Pattern);
    WriteLn(Name, ' made');
    for S in Items do
      WriteLn('  ', Rel(S));
    WriteLn(Name, ' listed');
  except
    on E: Exception do
      WriteLn(Name, ' ', E.ClassName, ': ', StringReplace(E.Message, Root, '<root>', [rfIgnoreCase]));
  end;
end;

procedure Errors;
begin
  Refused('missing', TPath.Combine(Root, 'missing'), '*');
  Refused('empty pattern', Root, '');
  Refused('bad pattern', Root, 'a|b');
  Refused('empty path', '', '*');
  Refused('a file', TPath.Combine(Root, 'one.txt'), '*');
end;

procedure Clean;
begin
  TDirectory.Delete(Root, True);
  WriteLn('cleaned ', not TDirectory.Exists(Root));
end;

begin
  Make;
  try
    Overloads;
    Lazy;
    Counter;
    Errors;
  finally
    Clean;
  end;
end.

(* Output:
files: one.txt three.log Two.TXT
files *.txt: one.txt Two.TXT
files all: a\four.txt b\five.txt b\inner\six.txt one.txt three.log Two.TXT
files predicate: one.txt Two.TXT
files pattern predicate: Two.TXT
files all predicate: a\four.txt b\five.txt b\inner\six.txt one.txt Two.TXT
files cased: a\four.txt b\five.txt b\inner\six.txt one.txt
dirs: a b c.dir
dirs b*: b
dirs all: a b b\inner c.dir
dirs all predicate: a b b\inner c.dir
entries: a b c.dir one.txt three.log Two.TXT
entries *.dir: c.dir
entries all: a a\four.txt b b\five.txt b\inner b\inner\six.txt c.dir one.txt three.log Two.TXT
made
enumerator
  predicate four.txt
  body a\four.txt
  predicate five.txt
  body b\five.txt
  predicate six.txt
  body b\inner\six.txt
  predicate one.txt
  body one.txt
  predicate three.log
  body three.log
  predicate Two.TXT
  body Two.TXT
again FALSE
after Reset   predicate four.txt
TRUE
second enumerator   predicate five.txt
TRUE b\five.txt
counter 1 2 3 4
missing EDirectoryNotFoundException: The specified path was not found
[<root>\missing]
empty pattern EInOutArgumentException: Search pattern is empty
bad pattern EInOutArgumentException: Invalid characters in search pattern
[a|b]
empty path EInOutArgumentException: Path is empty
a file EDirectoryNotFoundException: The specified path was not found
[<root>\one.txt]
cleaned TRUE
*)
