//! Native 1080p output for the 1.0.2.1 renderer. The screen setter and original
//! instruction checks come from avatarmanz/VIctory-7900XTX e151e71f and 45cad4c5.
//! Render scale remains independent. With scale 1, both scene and output are 1080p.

use super::{Patch, apply};

/// A place to change: its offset in the image and the bytes there
/// (compared first; the replacement is at most as long).
struct Site {
    at: usize,
    what: &'static str,
    bytes: &'static [u8],
}

/// The screen size setter, its screen height, and what +0x22434a0 calls when
/// the height changed.
const SET_SCREEN_SIZE: usize = 0x2478130;
const SCREEN_HEIGHT: usize = 0xa9438d0;
const HEIGHT_CHANGED: usize = 0xd8c3a0;

/// +0x22434a0 from +0x224352b to +0x2243568: the settings' size handed to
/// the screen size.
const OUTPUT: Site = Site {
    at: 0x224352b,
    what: "settings' output size applied",
    bytes: &[
        0x8b, 0x0d, 0x9b, 0x03, 0x70, 0x08, // mov ecx, [+0xa9438cc]
        0x8b, 0x86, 0x04, 0x02, 0x00, 0x00, // mov eax, [rsi+204h]
        0x39, 0xc1, 0x75, 0x0d, // cmp ecx, eax ; jne
        0x8b, 0x96, 0x08, 0x02, 0x00, 0x00, // mov edx, [rsi+208h]
        0xe8, 0xea, 0x4b, 0x23, 0x00, 0xeb, 0x20, // call +0x2478130 ; jmp +0x2243568
        0x8b, 0xbe, 0x08, 0x02, 0x00, 0x00, // mov edi, [rsi+208h]
        0x8b, 0x2d, 0x7c, 0x03, 0x70, 0x08, // mov ebp, [+0xa9438d0]
        0x89, 0xc1, 0x89, 0xfa, // mov ecx, eax ; mov edx, edi
        0xe8, 0xd3, 0x4b, 0x23, 0x00, // call +0x2478130
        0x39, 0xfd, 0x74, 0x07, 0xb1, 0x01, // cmp ebp, edi ; je ; mov cl, 1
        0xe8, 0x38, 0x8e, 0xb4, 0xfe, // call +0xd8c3a0
    ],
};

/// +0x247ad10, after the back buffers are made in their pool (64 MB on
/// Series X, 82 MB on Series S, from +0x247ad45): `int3` unless less than
/// 2 MB of the pool is left over. Sized for 3840x2160; at 1920x1080 49 MB
/// are left (run res-1 stopped here). With another output size the check
/// is given the additional slack from two smaller RGBA8 buffers.
const POOL_CHECK: Site = Site {
    at: 0x247af25,
    what: "back buffer pool's left-over check",
    bytes: &[0x48, 0x3d, 0xff, 0xff, 0x1f, 0x00, 0x76, 0x01, 0xcc], // cmp rax, 1FFFFFh ; jbe +1 ; int3
};

fn rel(to: usize, next: usize) -> [u8; 4] {
    ((to as i64 - next as i64) as i32).to_le_bytes()
}

/// What goes at [`OUTPUT`] for `width` x `height` (the same length).
fn output_code(width: u32, height: u32) -> Vec<u8> {
    let at = OUTPUT.at;
    let mut c = Vec::with_capacity(OUTPUT.bytes.len());
    c.push(0xb8); // mov eax, width
    c.extend(width.to_le_bytes());
    c.extend([0x89, 0x86, 0x04, 0x02, 0x00, 0x00]); // mov [rsi+204h], eax
    c.push(0xbf); // mov edi, height
    c.extend(height.to_le_bytes());
    c.extend([0x89, 0xbe, 0x08, 0x02, 0x00, 0x00]); // mov [rsi+208h], edi
    c.extend([0x8b, 0x2d]); // mov ebp, [screen height]
    c.extend(rel(SCREEN_HEIGHT, at + c.len() + 4));
    c.extend([0x89, 0xc1, 0x89, 0xfa]); // mov ecx, eax ; mov edx, edi
    c.push(0xe8); // call the setter
    c.extend(rel(SET_SCREEN_SIZE, at + c.len() + 4));
    let end = OUTPUT.bytes.len();
    c.extend([0x39, 0xfd, 0x74, (end - (c.len() + 4)) as u8]); // cmp ebp, edi ; je end
    c.extend([0xb1, 0x01, 0xe8]); // mov cl, 1 ; call
    c.extend(rel(HEIGHT_CHANGED, at + c.len() + 4));
    c.extend([0xeb, (end - (c.len() + 2)) as u8]); // jmp end
    c.resize(end, 0xcc);
    c
}

/// Two 4-byte-per-pixel back buffers shrink from 4K to 1080p. Keep
/// the title's original 2 MiB slop in addition to the unused pixel bytes.
/// A missing 1080p back buffer still leaves too much space and fails the check.
fn pool_bound() -> Vec<u8> {
    let mut bytes = POOL_CHECK.bytes.to_vec();
    let fewer_pixels: u32 = 3840 * 2160 - 1920 * 1080;
    let maximum_unused = 0x1f_ffff + 2 * 4 * fewer_pixels;
    bytes[2..6].copy_from_slice(&maximum_unused.to_le_bytes());
    bytes
}

/// The caller verified the original image digest and no title threads are running.
pub(super) unsafe fn apply_to_image(base: usize) -> usize {
    let screen = output_code(1920, 1080);
    let pool = pool_bound();
    let patches = [
        Patch {
            what: POOL_CHECK.what,
            rva: POOL_CHECK.at,
            expect: POOL_CHECK.bytes,
            new: &pool,
        },
        Patch {
            what: OUTPUT.what,
            rva: OUTPUT.at,
            expect: OUTPUT.bytes,
            new: &screen,
        },
    ];
    for patch in &patches {
        // SAFETY: these sites are in the text of the exact, mapped image.
        let bytes = unsafe {
            std::slice::from_raw_parts((base + patch.rva) as *const u8, patch.expect.len())
        };
        if bytes != patch.expect {
            tracing::warn!(site = patch.what, "native 1080p output signature differs");
            return 0;
        }
    }
    // Install the accounting adjustment first. If writing the settings hook
    // fails, restore the original bound before the title starts running.
    if !unsafe { apply(base, &patches[0]) } {
        return 0;
    }
    if !unsafe { apply(base, &patches[1]) } {
        let restore = Patch {
            what: "restore 4K back-buffer accounting",
            rva: POOL_CHECK.at,
            expect: &pool,
            new: POOL_CHECK.bytes,
        };
        assert!(
            unsafe { apply(base, &restore) },
            "could not restore back-buffer accounting"
        );
        return 0;
    }
    tracing::info!(width = 1920, height = 1080, "native title output selected");
    2
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn smaller_output_preserves_the_back_buffer_capacity_check() {
        let code = pool_bound();
        assert_eq!(code[..2], POOL_CHECK.bytes[..2]);
        assert_eq!(code[6..], POOL_CHECK.bytes[6..]);
        let bound = u32::from_le_bytes(code[2..6].try_into().unwrap());
        let surface = 1920 * 1080 * 4;
        assert!(64 * 1024 * 1024 - surface * 2 <= bound);
        assert!(64 * 1024 * 1024 - surface > bound);
    }
    /// The calls and loads in the bytes compared are the ones the
    /// replacement keeps.
    #[test]
    fn the_output_block_is_the_titles() {
        let b = OUTPUT.bytes;
        assert_eq!(b.len(), 61);
        let target = |op_end: usize| {
            (OUTPUT.at + op_end) as i64
                + i64::from(i32::from_le_bytes(
                    b[op_end - 4..op_end].try_into().unwrap(),
                ))
        };
        assert_eq!(target(27), SET_SCREEN_SIZE as i64);
        assert_eq!(target(50), SET_SCREEN_SIZE as i64);
        assert_eq!(target(61), HEIGHT_CHANGED as i64);
        assert_eq!(target(41), SCREEN_HEIGHT as i64);
        assert_eq!(target(6), (SCREEN_HEIGHT - 4) as i64, "the width before it");
        // jne to the else path at 29; jmp +0x20 and je +7 both land at the end.
        assert_eq!((b[14], 16 + b[15] as usize), (0x75, 29));
        assert_eq!((b[27], 29 + b[28] as usize), (0xeb, 61));
        assert_eq!((b[52], 54 + b[53] as usize), (0x74, 61));
    }

    #[test]
    fn the_output_code_keeps_the_titles_else_path() {
        let c = output_code(1920, 1080);
        assert_eq!(c.len(), OUTPUT.bytes.len());
        assert_eq!(c[0], 0xb8);
        assert_eq!(c[1..5], 1920u32.to_le_bytes());
        assert_eq!(c[5..11], [0x89, 0x86, 0x04, 0x02, 0x00, 0x00]);
        assert_eq!(c[12..16], 1080u32.to_le_bytes());
        assert_eq!(c[16..22], [0x89, 0xbe, 0x08, 0x02, 0x00, 0x00]);
        let target = |op_end: usize| {
            (OUTPUT.at + op_end) as i64
                + i64::from(i32::from_le_bytes(
                    c[op_end - 4..op_end].try_into().unwrap(),
                ))
        };
        assert_eq!(c[22..24], [0x8b, 0x2d]);
        assert_eq!(target(28), SCREEN_HEIGHT as i64);
        assert_eq!(c[32], 0xe8);
        assert_eq!(target(37), SET_SCREEN_SIZE as i64);
        assert_eq!(c[37..40], [0x39, 0xfd, 0x74]);
        assert_eq!(41 + c[40] as usize, 61, "je lands at the end");
        assert_eq!(c[43], 0xe8);
        assert_eq!(target(48), HEIGHT_CHANGED as i64);
        assert_eq!(c[48], 0xeb);
        assert_eq!(50 + c[49] as usize, 61, "jmp lands at the end");
        assert!(c[50..].iter().all(|&x| x == 0xcc));
    }
}
