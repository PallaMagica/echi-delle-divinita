// LibreSprite native refinement of the supplied 16x16, two-frame Omino.ase.
// Invoke after opening ArtSources/Characters/omino-original.ase in batch mode.
// Save as a NEW file with --save-as. Never overwrite the user's original.
var sprite = app.activeSprite;
if (!sprite || sprite.width !== 16 || sprite.height !== 16)
    throw new Error('Expected the original 16x16 Omino document.');
var rgba = app.pixelColor;
var palette = {
    '.': rgba.rgba(0, 0, 0, 0),
    H: rgba.rgba(112, 75, 57, 255),
    S: rgba.rgba(226, 190, 136, 255),
    G: rgba.rgba(60, 101, 76, 255)
};
// Ten pixels tall: tousled brown hair, bare torso and green shorts.
// No facial microdetails; the silhouette must read at village zoom.
var poses = [
    ['..HH..', '.HHHH.', '.HSSS.', '..SS..', '.SSSS.', 'SSSSSS', 'S.GG.S', '..GG..', '..SS..', '.S..S.'],
    ['..HH..', '.HHHH.', '.HSSS.', '..SS..', '.SSSS.', '.SSSS.', 'S.GG.S', '..GG..', '..SS..', '.S..S.']
];
var layer = sprite.layer(0);
if (layer.celCount !== 2) throw new Error('Expected the original two-frame animation.');
layer.name = 'Omino - hair skin shorts';
for (var f = 0; f < layer.celCount; f++) {
    var cel = layer.cel(f);
    var image = cel.image;
    image.clear(0);
    for (var y = 0; y < 10; y++) {
        for (var x = 0; x < 6; x++) {
            var px = 5 + x - cel.x;
            var py = 5 + y - cel.y;
            if (px < 0 || py < 0 || px >= image.width || py >= image.height)
                throw new Error('Original cel cannot hold the refined silhouette.');
            image.putPixel(px, py, palette[poses[f][y][x]]);
        }
    }
}
sprite.commit();
console.log('Refined Omino: 16x16 canvas, 6x10 silhouette, three opaque colors, two frames.');
