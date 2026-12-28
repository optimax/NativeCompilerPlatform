program PublishedFields;

{ A class's published fields by name (TO-DO-PAS "Native Pascal: TObject.FieldAddress and the Classes of Published
  Fields"): TObject.FieldAddress of a field declared published, or in the default section of a class with RTTI, the
  class's or an ancestor's, whatever its letters' case; nil for a private or public field's name, a published field of
  an interface type (not in Delphi's table of fields, which has classes' only) and an unknown name; a field set through
  its address; TComponent's owner's field of its name set to it where it is named, renamed, inserted, removed or freed,
  as Delphi's SetReference sets it. Its output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes;

type
  TPart = class(TComponent)
  end;

  TOtherPart = class(TPart)
  end;

  IThing = interface
    ['{4D6A1E2B-8C3F-4A57-9E21-0B7C5D3F6A18}']
  end;

  TBox = class(TComponent)
    Part: TPart;
    Second: TOtherPart;
  private
    FHidden: TPart;
  public
    Visible: TPart;
  published
    Third: TPart;
    Thing: IThing;
  end;

  TBigBox = class(TBox)
  published
    Extra: TOtherPart;
  end;

  PPart = ^TPart;

procedure Show(Box: TBox; const Name: string);
var
  Address: Pointer;
begin
  Address := Box.FieldAddress(Name);
  if Address = nil then
    Writeln(Name, ': none')
  else if PPart(Address)^ = nil then
    Writeln(Name, ': nil')
  else
    Writeln(Name, ': ', PPart(Address)^.Name);
end;

var
  Box: TBigBox;
  Part: TPart;
begin
  Box := TBigBox.Create(nil);
  Part := TPart.Create(Box);
  Part.Name := 'PartOne';
  PPart(Box.FieldAddress('Part'))^ := Part;
  Writeln('set ', Box.Part = Part);
  Part := TOtherPart.Create(Box);
  Part.Name := 'ExtraOne';
  PPart(Box.FieldAddress('EXTRA'))^ := Part;
  Writeln('set ', Box.Extra = Part);
  Box.Third := TPart.Create(Box);
  Box.Third.Name := 'ThirdOne';
  Show(Box, 'Part');
  Show(Box, 'part');
  Show(Box, 'Second');
  Show(Box, 'Third');
  Show(Box, 'Extra');
  Show(Box, 'FHidden');
  Show(Box, 'Visible');
  Show(Box, 'Nothing');
  Writeln('an interface''s ', Box.FieldAddress('Thing') = nil);
  Writeln('ancestor''s ', Box.FieldAddress('Second') = @Box.Second, ' ', TBox(Box).FieldAddress('Extra') <> nil);

  Part := TPart.Create(Box);
  Part.Name := 'Second';
  Writeln('named Second ', Box.Second = Part);
  Part.Name := 'Moved';
  Writeln('renamed ', Box.Second = nil);
  Part.Name := 'Visible';
  Writeln('a public field''s name ', Box.Visible = nil);
  Part := TPart.Create(nil);
  Part.Name := 'Part';
  Box.Part := nil;
  Box.InsertComponent(Part);
  Writeln('inserted ', Box.Part = Part);
  Box.RemoveComponent(Part);
  Writeln('removed ', Box.Part = nil);
  Part.Free;
  Part := TPart.Create(Box);
  Part.Name := 'Third';
  Writeln('third ', Box.Third = Part, ' ', Box.FindComponent('ThirdOne') <> nil);
  Part.Free;
  Writeln('freed ', Box.Third = nil);
  Box.Free;
end.

(* Output:
set TRUE
set TRUE
Part: PartOne
part: PartOne
Second: nil
Third: ThirdOne
Extra: ExtraOne
FHidden: none
Visible: none
Nothing: none
an interface's TRUE
ancestor's TRUE TRUE
named Second TRUE
renamed TRUE
a public field's name TRUE
inserted TRUE
removed TRUE
third TRUE TRUE
freed TRUE
*)
