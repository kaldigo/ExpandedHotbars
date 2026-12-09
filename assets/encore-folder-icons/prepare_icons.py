"""Record imagegen concepts, and export generated folder images with the approved native alpha mask."""
from pathlib import Path
import json,sys,re,hashlib
from PIL import Image,ImageChops,ImageDraw,ImageFont
HERE=Path(__file__).resolve().parent
REPO=HERE.parents[1]
SPECS=[
 ('Dances','warm bronze','A simplified ivory faceless dancer in a lively bent-knee dance pose, with two musical notes.'),
 ('Solo','muted cobalt blue','One simplified ivory faceless standing performer under a small spotlight cone.'),
 ('Pop & K-Pop','dusty rose pink','A diagonally tilted stage microphone with one bold musical note and two small energetic motion marks.'),
 ('Vocaloid & J-Pop','muted turquoise','A futuristic studio microphone between a pair of chunky headphones, with a small musical note.'),
 ('Games & Memes','muted violet','A chunky game controller with two large buttons and a tiny playful four-point sparkle.'),
 ('Ballet','soft mauve','A simplified ivory faceless ballet dancer balancing in an elegant arabesque pose with arms gracefully lifted.'),
 ('Pole','muted burgundy','A simplified ivory faceless acrobatic dancer in a side balance beside a straight vertical dance pole. Abstract sports pictogram, non-explicit.'),
 ('Duo','muted amber','Two simplified ivory faceless performers facing one another with hands lightly linked in a partnered dance pose.'),
 ('Now I Know','muted sky blue','A large glowing lightbulb above two small interlinked musical notes, conveying a sudden discovery.'),
 ('Will Power','muted crimson','A confident ivory clenched raised fist with a small starburst behind it, conveying determination.'),
 ('Idles','muted sage green','A relaxed simplified ivory faceless person casually resting beside a small hourglass.'),
 ('Standing','muted slate blue','A simplified ivory faceless person standing upright, hands resting on hips, a clear balanced silhouette.'),
 ('Ground Sitting','muted terracotta','A simplified ivory faceless person sitting cross-legged on a small round cushion.'),
 ('Chairs & Benches','muted olive','One elegant ivory chair beside a small simple park bench, strong recognizable seat silhouettes.'),
 ('Leaning','muted denim blue','A simplified ivory faceless person leaning one shoulder casually against a short brick wall.'),
 ('Lying & Reclining','muted lavender','A simplified ivory faceless person reclining comfortably along a chaise lounge, one arm resting behind the head.'),
 ('Activities & Props','muted golden brown','An ivory theatrical top hat, a small star-tipped magician wand and one simple juggling ball.'),
 ('Gestures & Interactions','muted teal','Two simplified ivory hands reaching toward one another in a friendly greeting, with two small greeting motion marks.'),
 ('Cheers & Celebrations','muted coral','Two small ivory celebration cups clinking beneath a three-ray burst and a few tiny confetti diamonds.'),
 ('Gestures','muted mint green','One clearly readable ivory open hand making a friendly waving gesture, with two short curved motion marks.'),
 ('Flourishes','muted royal purple','A graceful curling ivory ribbon looping around a small four-point star, a theatrical flourish.'),
 ('Affection','muted dusty pink','A large ivory heart nestled between two cute simple ivory cat paws, conveying gentle affection.'),
 ('Playful Interactions','muted apricot','Two cute ivory cat paws playfully batting a little star-shaped toy between them.'),
 ('NSFW','muted dark plum','An elegant ivory masquerade eye mask above a small closed heart-shaped padlock. Discreet fantasy theatre symbolism only, non-explicit.'),
 ('Seated & Reclining','muted aubergine','A plush ivory chaise lounge with a round pillow and a small crescent moon above it. No person.'),
 ('Props & Devices','muted petrol blue','A small ivory gear wheel beside a star-tipped magic wand and a rounded toolbox, compact fantasy gadget emblem.'),
 ('Seated & Ground','muted russet','Two ivory cushions, one upright and one flat on a short floor line, with a small seated-person silhouette above them.'),
 ('Scenes','muted wine red','An ivory theatre stage with two drawn-back curtains framing a single bright four-point star.'),
 ('Mechanical','muted steel blue','Two interlocking ivory cogwheels with one short piston beside them, a readable clockwork emblem.'),
 ('Creature & Fantasy','muted emerald','A cute friendly ivory dragon head with rounded horns and small pointed ears, beside one faceted magic crystal.'),
 ('Funny','muted warm honey gold','One classic ivory comedy theatre mask with a broad laughing mouth, curved joyful eyes and two short playful laughter marks. A friendly laughing comedy emblem, clearly readable at small sizes.'),
 ('Summons & Effects','muted luminous blue violet','A simple ivory circular summoning ring on a slight perspective tilt, with a small faceted magic crystal rising above it and three large bright four-point ivory magical sparks. A clear magical summoning and visual-effects emblem.'),
]
BASE='Create one original square fantasy MMORPG emote UI icon matching vanilla FFXIV emote icons: a large centred simplified ivory pictogram with soft bevelled painted shading and a deep soft charcoal drop shadow, readable at 48 pixels. SUBJECT: {concept} BACKGROUND: muted desaturated {palette} softly mottled gradient filling the square edge to edge. One tiny ivory sparkle upper right and a tiny unobtrusive ivory folder-tab badge lower right to signal a folder. Generous clear margin. No letters, words, numbers, logos, border, grid, photographic details or realistic anatomy. Entirely non-explicit fantasy/everyday symbolism. Single opaque square image; corners masked separately.'
def slug(name):return '-'.join(re.findall('[a-z0-9]+',name.lower()))
if '--prepare' in sys.argv:
 data=[dict(name=n,slug=slug(n),palette=p,concept=c,prompt=BASE.format(concept=c,palette=p)) for n,p,c in SPECS]
 (HERE/'prompts.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
 print(json.dumps(data));sys.exit()
source=Path(sys.argv[1]);mask=Image.open(sys.argv[2]).getchannel('A')
output=REPO/'ExpandedHotbars/images/encore-folders';output.mkdir(exist_ok=True)
manifest=[]
for name,palette,concept in SPECS:
 filename=slug(name)+'.png'
 with Image.open(source/filename) as original:
  assert original.width==original.height
  icon=original.convert('RGBA').resize((256,256),Image.Resampling.LANCZOS)
  icon.putalpha(ImageChops.multiply(icon.getchannel('A'),mask.resize(icon.size,Image.Resampling.LANCZOS)))
  icon.save(output/filename)
 manifest.append(dict(Name=name,File=filename,Sha256=hashlib.sha256((output/filename).read_bytes()).hexdigest()))
(output/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',16)
sheet=Image.new('RGB',(1050,((len(manifest)+4)//5)*196+30),'#1b1d23');draw=ImageDraw.Draw(sheet)
for i,a in enumerate(manifest):
 im=Image.open(output/a['File']).resize((144,144),Image.Resampling.LANCZOS)
 x=20+(i%5)*208;y=16+(i//5)*196;sheet.paste(im,(x,y),im)
 words=a['Name'].split();lines=['']
 for word in words:
  if len(lines[-1])+len(word)>21:lines.append(word)
  else:lines[-1]+=(' ' if lines[-1] else '')+word
 draw.multiline_text((x,y+150),'\n'.join(lines),font=font,fill='white')
sheet.save(source.parent/'folder-icons-preview.png')
print(json.dumps(dict(folder_icons=len(manifest),output=str(output))))
