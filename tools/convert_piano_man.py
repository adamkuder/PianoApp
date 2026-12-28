"""Convert the user-provided MuseScore vector PDF, not arbitrary scanned scores.

Requires pdfplumber. Keeps an audit JSON of glyphs and measure timing for review.
Usage: python tools/convert_piano_man.py INPUT.pdf OUTPUT.musicxml
"""
import json
import sys
import itertools
from pathlib import Path
import xml.etree.ElementTree as ET
import pdfplumber


def positions(page):
    return [dict(c, x=c['matrix'][4], y=page.height-c['matrix'][5]) for c in page.chars]


def extract(path):
    measures = []
    clefs = ['G', 'F']
    for page_index, page in enumerate(pdfplumber.open(path).pages):
        chars = positions(page)
        ys = sorted(set(round(l['top'], 2) for l in page.lines if l['width'] > 30 and l['height'] < .01))
        staves = []
        while ys:
            y = ys.pop(0)
            if all(any(abs(z-y-i*5.000315)<.05 for z in ys) for i in range(1,5)):
                staves.append(y)
                ys = [z for z in ys if z > y+20.05]
        assert len(staves) % 2 == 0, staves
        for system in range(len(staves)//2):
            tops = staves[system*2:system*2+2]
            bars = sorted(set(round(l['x0'],3) for l in page.lines
                if l['width'] < .01 and abs(l['top']-tops[0])<.3 and l['height']>40))
            # Double barlines belong to the same boundary.
            bars = [x for i,x in enumerate(bars) if i==len(bars)-1 or bars[i+1]-x>4]
            for left,right in zip(bars,bars[1:]):
                number = len(measures)+1
                events = []
                for staff,top in enumerate(tops,1):
                    boundary = (tops[0]+tops[1])/2+10
                    local = [c for c in chars if left<c['x']<right and
                        (top-40 < c['y'] < top+45) and
                        (c['y'] < boundary if staff==1 else c['y'] >= boundary)]
                    clef_changes = sorted([c for c in local if c['text'] in ('\ue050','\ue062')],key=lambda c:c['x'])
                    notes = sorted([c for c in local if c['text'] in ('\ue0a3','\ue0a4','\ue4e5','\ue4e6')],key=lambda c:c['x'])
                    accidentals = {}
                    for c in notes:
                        while clef_changes and clef_changes[0]['x'] < c['x']:
                            clefs[staff-1] = 'G' if clef_changes.pop(0)['text']=='\ue050' else 'F'
                        rest = c['text'] in ('\ue4e5','\ue4e6')
                        duration = 2 if c['text']=='\ue0a3' else .5 if c['text']=='\ue4e6' else 1
                        stems = [l for l in page.lines if l['width']<.01 and 9<l['height']<38
                            and min(abs(l['x0']-c['x']-.4),abs(l['x0']-c['x']-6.1))<.5
                            and l['top']-1<c['y']<l['bottom']+1]
                        stem = min(stems,key=lambda l:min(abs(l['top']-c['y']),abs(l['bottom']-c['y']))) if stems and not rest else None
                        direction = 'up' if stem and abs(stem['bottom']-c['y'])<abs(stem['top']-c['y']) else 'down'
                        if not rest:
                            assert stem, (number,staff,c['x'],c['y'])
                            tip = stem['top'] if direction=='up' else stem['bottom']
                            beams = [b for b in page.curves+page.rects if b['height']<8 and not any(k[0]=='c' for k in b.get('path',[]))
                                and b['x0']-.5 <= stem['x0'] <= b['x1']+.5 and b['top']-3 <= tip <= b['bottom']+3]
                            flags = [f for f in local if f['text'] in ('\ue240','\ue241')
                                and abs(f['x']-stem['x0'])<1 and abs(f['y']-tip)<3]
                            if c['text']=='\ue0a4' and (beams or flags): duration=.5
                            dots = [d for d in local if d['text']=='\ue1e7' and 6<c['x0']*-1+d['x']<12
                                and abs(d['y']-c['y'])<3]
                            if dots: duration *= 1.5
                        diatonic = (30 if clefs[staff-1]=='G' else 18)+round((top+20.00126-c['y'])/2.5001575)
                        octave,degree = divmod(diatonic,7)
                        step = 'CDEFGAB'[degree]
                        alter = 1 if number>=71 and step=='F' else 0
                        signs = [a for a in local if a['text'] in ('\ue262','\ue261')
                            and 0<c['x']-a['x']<11 and abs(a['y']-c['y'])<.1]
                        if signs: accidentals[diatonic] = 1 if signs[-1]['text']=='\ue262' else 0
                        alter = accidentals.get(diatonic,alter)
                        events.append(dict(staff=staff,x=round(c['x'],3),y=round(c['y'],3),
                            duration=duration,rest=rest,stem=direction,step=step,octave=octave,alter=alter,
                            stem_x=round(stem['x0'],3) if stem else None))
                    for c in clef_changes:
                        clefs[staff-1] = 'G' if c['text']=='\ue050' else 'F'
                measures.append(dict(number=number,page=page_index+1,system=system+1,left=left,right=right,events=events))
    return measures


def time_events(measures):
    for m in measures:
        for staff in (1,2):
            events = [e for e in m['events'] if e['staff']==staff]
            # Engraver displaced heads horizontally to avoid colliding voices.
            if staff==1 and m['number'] in (75,83):
                first = min(e['x'] for e in events)
                for e in events:
                    if e['x'] < first+13: e['x'] = first
            cursor = 0
            for x in sorted(set(e['x'] for e in events)):
                group = [e for e in events if e['x']==x]
                for e in group: e['beat'] = cursor
                cursor += min(e['duration'] for e in group)
            assert cursor==3, (m['number'],staff,cursor)
        for a,b in itertools.combinations(m['events'],2):
            if abs(a['x']-b['x'])<.1:
                assert a['beat']==b['beat'], (m['number'],a,b)
        for e in m['events']:
            assert e['beat']+e['duration']<=3, (m['number'],e)


# Reviewed against all four PDF pages. Pairs are ties, not phrase slurs.
TIES = [(1,2,'C',3),(2,2,'C',3),(5,2,'C',3),(6,2,'C',3),
        (11,1,'C',4),(15,1,'D',4),(19,1,'C',4),
        (23,2,'C',3),(24,2,'C',3),(29,1,'C',5),(37,1,'E',5),
        (43,1,'A',4),(45,1,'A',4),(49,1,'B',4),
        (51,1,'G',5),(52,1,'G',5),(57,1,'C',5),(65,1,'C',5),
        (85,1,'G',4),(86,1,'G',4),(89,1,'B',3),(89,1,'G',4),
        (89,2,'G',2),(89,2,'D',3)]


def write_xml(measures, path):
    root = ET.Element('score-partwise',version='4.0')
    def add(parent,tag,text=None,**attrs):
        el = ET.SubElement(parent,tag,attrs)
        if text is not None: el.text=str(text)
        return el
    add(add(root,'work'),'work-title','Piano Man — Billy Joel (PDF)')
    identification=add(root,'identification')
    add(identification,'creator','Billy Joel',type='composer')
    add(identification,'source','User-provided Piano Man.pdf; SheetMusicGo; beginner piano solo; 4 pages')
    part_list=add(root,'part-list')
    add(add(part_list,'score-part',id='P1'),'part-name','Piano')
    part=add(root,'part',id='P1')
    for number,staff,step,octave in TIES:
        match=lambda e: not e['rest'] and (e['staff'],e['step'],e['octave'])==(staff,step,octave)
        start=max(filter(match,measures[number-1]['events']),key=lambda e:e['beat'])
        stop=min(filter(match,measures[number]['events']),key=lambda e:e['beat'])
        assert start['beat']+start['duration']==3 and stop['beat']==0
        start['tie_start']=True
        stop['tie_stop']=True
    for m in measures:
        measure=add(part,'measure',number=str(m['number']))
        if m['number'] in (1,71):
            attrs=add(measure,'attributes')
            add(attrs,'divisions',2)
            add(add(attrs,'key'),'fifths',0 if m['number']==1 else 1)
            time=add(attrs,'time'); add(time,'beats',3); add(time,'beat-type',4)
            add(attrs,'staves',2)
            for staff,sign,line in ((1,'G',2),(2,'F',4)):
                clef=add(attrs,'clef',number=str(staff)); add(clef,'sign',sign); add(clef,'line',line)
            if m['number']==1:
                direction=add(measure,'direction'); add(direction,'sound',tempo='152')
        # Retain every voice explicitly using independent note positions.
        cursor=0
        for e in sorted(m['events'],key=lambda e:(e['staff'],e['beat'],e['rest'],e['y'])):
            if e['rest']: continue
            delta=e['beat']-cursor
            if delta: add(add(measure,'forward' if delta>0 else 'backup'),'duration',int(abs(delta)*2))
            n=add(measure,'note'); pitch=add(n,'pitch')
            add(pitch,'step',e['step'])
            if e['alter']: add(pitch,'alter',e['alter'])
            add(pitch,'octave',e['octave']); add(n,'duration',int(e['duration']*2))
            for flag in ('stop','start'):
                if e.get('tie_'+flag): add(n,'tie',type=flag)
            # Stable pitch-specific voices ensure ties survive changes of stem direction.
            add(n,'voice',str(e['staff']*100+e['octave']*7+'CDEFGAB'.index(e['step'])))
            add(n,'type',{.5:'eighth',1:'quarter',1.5:'quarter',2:'half',3:'half'}[e['duration']])
            if e['duration'] in (1.5,3): add(n,'dot')
            add(n,'stem',e['stem']); add(n,'staff',e['staff'])
            if e.get('tie_start') or e.get('tie_stop'):
                notation=add(n,'notations')
                for flag in ('stop','start'):
                    if e.get('tie_'+flag): add(notation,'tied',type=flag)
            cursor=e['beat']+e['duration']
    ET.indent(root)
    ET.ElementTree(root).write(path,encoding='utf-8',xml_declaration=True)


if __name__ == '__main__':
    measures = extract(sys.argv[1])
    assert len(measures)==90
    assert sum(not e['rest'] for m in measures for e in m['events'])==602
    time_events(measures)
    write_xml(measures,sys.argv[2])
    Path('tmp/pdfs/extracted.json').write_text(json.dumps(measures,indent=2))
    for m in measures:
        print(m['number'], ' | '.join(' '.join(f"{e['step']}{e['octave']}{'#' if e['alter'] else ''}:{e['duration']}{e['stem'][0]}@{e['x']}" if not e['rest'] else f"rest:{e['duration']}@{e['x']}" for e in m['events'] if e['staff']==s) for s in (1,2)))
