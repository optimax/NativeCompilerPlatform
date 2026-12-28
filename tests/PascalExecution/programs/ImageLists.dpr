program ImageLists;
{ System.ImageList (TO-DO-PAS "Compile VCL: System.ImageList"), as Vcl.ImgList uses it: a list derived from TBaseImageList
  (its DoChange and GetCount), links set to it and to another list, their OnChange given the list (nil for none) where
  their Images or ImageIndex change, not where the value is the same or IgnoreImages or IgnoreIndex says not to, a link
  class's virtual Create and Change; the list's Change calling DoChange at once or after the last EndUpdate, an EndUpdate
  too many; AddLink and DeleteLink called directly (a link held once, its Images the list or nil, nil ignored),
  LinkContains with its start index, Links numbered from 0 and EListError past them, of an empty list too; a link freed
  leaving its list without a change, a list freed setting its links' Images to nil (their OnChange called) and leaving
  a change waiting for EndUpdate undone. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.ImageList;

type
  TPictures = class(TBaseImageList)
  protected
    procedure DoChange; override;
    function GetCount: Integer; override;
  public
    Title: string;
    Changes: Integer;
    procedure Add(Link: TImageLink);
    procedure Delete(Link: TImageLink);
    function LinksHeld: Integer;
    function LinkAt(I: Integer): TImageLink;
    function Has(Link: TImageLink; Start: Integer): Boolean;
  end;

  TWatcher = class
    Name: string;
    procedure Changed(Sender: TObject);
  end;

  TMyLink = class(TImageLink)
  public
    constructor Create; override;
    procedure Change; override;
  end;

  TLinkClass = class of TImageLink;

procedure TPictures.DoChange;
begin
  Inc(Changes);
  Writeln('  DoChange ', Title, ' ', Changes, ' updating=', csUpdating in ComponentState);
end;

function TPictures.GetCount: Integer;
begin
  Result := 7;
end;

procedure TPictures.Add(Link: TImageLink);
begin
  AddLink(Link);
end;

procedure TPictures.Delete(Link: TImageLink);
begin
  DeleteLink(Link);
end;

function TPictures.LinksHeld: Integer;
begin
  Result := LinkCount;
end;

function TPictures.LinkAt(I: Integer): TImageLink;
begin
  Result := Links[I];
end;

function TPictures.Has(Link: TImageLink; Start: Integer): Boolean;
begin
  Result := LinkContains(Link, Start);
end;

procedure TWatcher.Changed(Sender: TObject);
begin
  if Sender = nil then
    Writeln('  OnChange ', Name, ' of nil')
  else
    Writeln('  OnChange ', Name, ' of ', (Sender as TPictures).Title);
end;

constructor TMyLink.Create;
begin
  inherited;
  Writeln('  TMyLink.Create index=', ImageIndex);
end;

procedure TMyLink.Change;
begin
  Writeln('  TMyLink.Change');
  inherited;
end;

function Where(Link: TImageLink): string;
begin
  if Link.Images = nil then
    Result := 'nil'
  else
    Result := (Link.Images as TPictures).Title;
end;

procedure TryLink(List: TPictures; Index: Integer);
begin
  try
    List.LinkAt(Index);
    Writeln('Links[', Index, ']: no error');
  except
    on E: Exception do
      Writeln('Links[', Index, ']: ', E.ClassName, ': ', E.Message);
  end;
end;

var
  L, L2: TPictures;
  A, B, C, D, M: TImageLink;
  WA, WB, WC: TWatcher;
  LinkClass: TLinkClass;
begin
  A := TImageLink.Create;
  Writeln('new: index=', A.ImageIndex, ' images=', Where(A), ' ignoreIndex=', A.IgnoreIndex, ' ignoreImages=', A.IgnoreImages);
  WA := TWatcher.Create; WA.Name := 'A'; A.OnChange := WA.Changed;
  B := TImageLink.Create; WB := TWatcher.Create; WB.Name := 'B'; B.OnChange := WB.Changed;
  C := TImageLink.Create; WC := TWatcher.Create; WC.Name := 'C'; C.OnChange := WC.Changed;
  D := TImageLink.Create;
  L := TPictures.Create(nil); L.Title := 'L';
  L2 := TPictures.Create(nil); L2.Title := 'L2';
  Writeln('count=', L.Count, ' links=', L.LinksHeld);
  TryLink(L, 0);
  Writeln('A.ImageIndex := 4 without images');
  A.ImageIndex := 4;
  Writeln('A.Images := L');
  A.Images := L;
  Writeln('links=', L.LinksHeld, ' A in ', Where(A));
  Writeln('A.Images := L again');
  A.Images := L;
  Writeln('A.ImageIndex := 3');
  A.ImageIndex := 3;
  Writeln('A.ImageIndex := 3 again');
  A.ImageIndex := 3;
  Writeln('B.IgnoreIndex; B.ImageIndex := 2');
  B.IgnoreIndex := True;
  B.ImageIndex := 2;
  Writeln('B.IgnoreImages; B.Images := L');
  B.IgnoreImages := True;
  B.Images := L;
  Writeln('C.Images := L');
  C.Images := L;
  Writeln('links=', L.LinksHeld);
  Writeln('L.Change');
  L.Change;
  Writeln('BeginUpdate twice, Change twice');
  L.BeginUpdate; L.BeginUpdate; L.Change; L.Change;
  Writeln('EndUpdate 1');
  L.EndUpdate;
  Writeln('EndUpdate 2');
  L.EndUpdate;
  Writeln('BeginUpdate, EndUpdate without a change');
  L.BeginUpdate; L.EndUpdate;
  Writeln('EndUpdate too many');
  L.EndUpdate;
  Writeln('Has A from 0: ', L.Has(A, 0), ' from 2: ', L.Has(A, 2), ' from -1: ', L.Has(A, -1), ' from 9: ', L.Has(A, 9));
  Writeln('Has D: ', L.Has(D, 0), ' Has nil: ', L.Has(nil, -1));
  Writeln('Links[0] is A: ', L.LinkAt(0) = A, ' Links[2] is C: ', L.LinkAt(2) = C);
  TryLink(L, 3);
  TryLink(L, -1);
  Writeln('C.Images := L2');
  C.Images := L2;
  Writeln('links=', L.LinksHeld, ' ', L2.LinksHeld);
  Writeln('C.Images := nil');
  C.Images := nil;
  Writeln('links=', L2.LinksHeld, ' C.ImageIndex=', C.ImageIndex);
  Writeln('L2.Add(C) directly');
  L2.Add(C);
  Writeln('links=', L2.LinksHeld, ' C in ', Where(C));
  Writeln('L2.Add(C) again, L2.Add(nil)');
  L2.Add(C);
  L2.Add(nil);
  Writeln('links=', L2.LinksHeld);
  Writeln('L2.Delete(A), not there');
  L2.Delete(A);
  Writeln('A in ', Where(A), ' links=', L.LinksHeld, ' ', L2.LinksHeld);
  Writeln('A.Images := L: A is still held by L');
  A.Images := L;
  Writeln('links=', L.LinksHeld, ' A in ', Where(A));
  Writeln('L2.Delete(C), L2.Delete(nil)');
  L2.Delete(C);
  L2.Delete(nil);
  Writeln('links=', L2.LinksHeld, ' C in ', Where(C));
  Writeln('L2.Change');
  L2.Change;
  Writeln('D.Images := L; D.Free');
  D.Images := L;
  Writeln('links=', L.LinksHeld);
  D.Free;
  Writeln('links=', L.LinksHeld, ' Links[0] is A: ', L.LinkAt(0) = A, ' Links[1] is B: ', L.LinkAt(1) = B);
  LinkClass := TMyLink;
  M := LinkClass.Create;
  M.OnChange := WC.Changed;
  Writeln('M.Images := L');
  M.Images := L;
  Writeln('M.IgnoreIndex; M.ImageIndex := 1');
  M.IgnoreIndex := True;
  M.ImageIndex := 1;
  Writeln('C.Images := L2; L.BeginUpdate; L.Change; L.Free');
  C.Images := L2;
  L.BeginUpdate;
  L.Change;
  L.Free;
  Writeln('A in ', Where(A), ' B in ', Where(B), ' M in ', Where(M), ' A.ImageIndex=', A.ImageIndex);
  Writeln('A.Images := nil after the list is gone');
  A.Images := nil;
  Writeln('L2.Free');
  L2.Free;
  Writeln('C in ', Where(C));
  A.Free; B.Free; C.Free; M.Free;
  WA.Free; WB.Free; WC.Free;
  Writeln('end');
end.

(* Output:
new: index=-1 images=nil ignoreIndex=FALSE ignoreImages=FALSE
count=7 links=0
Links[0]: EListError: List index out of bounds (0).  TPictures is empty
A.ImageIndex := 4 without images
  OnChange A of nil
A.Images := L
  OnChange A of L
links=1 A in L
A.Images := L again
A.ImageIndex := 3
  OnChange A of L
A.ImageIndex := 3 again
B.IgnoreIndex; B.ImageIndex := 2
B.IgnoreImages; B.Images := L
C.Images := L
  OnChange C of L
links=3
L.Change
  DoChange L 1 updating=FALSE
BeginUpdate twice, Change twice
EndUpdate 1
EndUpdate 2
  DoChange L 2 updating=FALSE
BeginUpdate, EndUpdate without a change
EndUpdate too many
Has A from 0: TRUE from 2: TRUE from -1: TRUE from 9: TRUE
Has D: FALSE Has nil: FALSE
Links[0] is A: TRUE Links[2] is C: TRUE
Links[3]: EListError: List index out of bounds (3).  TPictures range is 0..2
Links[-1]: EListError: List index out of bounds (-1).  TPictures range is 0..2
C.Images := L2
  OnChange C of L2
links=2 1
C.Images := nil
  OnChange C of nil
links=0 C.ImageIndex=-1
L2.Add(C) directly
links=1 C in L2
L2.Add(C) again, L2.Add(nil)
links=1
L2.Delete(A), not there
A in nil links=2 1
A.Images := L: A is still held by L
  OnChange A of L
links=2 A in L
L2.Delete(C), L2.Delete(nil)
links=0 C in nil
L2.Change
  DoChange L2 1 updating=FALSE
D.Images := L; D.Free
links=3
links=2 Links[0] is A: TRUE Links[1] is B: TRUE
  TMyLink.Create index=-1
M.Images := L
  TMyLink.Change
  OnChange C of L
M.IgnoreIndex; M.ImageIndex := 1
C.Images := L2; L.BeginUpdate; L.Change; L.Free
  OnChange C of L2
  TMyLink.Change
  OnChange C of nil
  OnChange A of nil
A in nil B in nil M in nil A.ImageIndex=3
A.Images := nil after the list is gone
L2.Free
  OnChange C of nil
C in nil
end
*)
