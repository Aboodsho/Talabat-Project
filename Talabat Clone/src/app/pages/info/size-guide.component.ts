import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

type FitGender = 'female' | 'male';
type SizeKey = 'XS' | 'S' | 'M' | 'L' | 'XL' | '2XL' | '3XL';
interface MeasurementRow { label: string; values: number[]; }
interface FitChart { eu: number[]; rows: MeasurementRow[]; }

@Component({
  selector: 'app-size-guide',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <main class="fit-page">
      <a class="back-link" routerLink="/">← Back to Near Fashion</a>
      <header class="fit-heading">
        <small>FIT &amp; SIZING</small>
        <h1>Size guide</h1>
        <p>Find your starting size, then compare garment measurements before you order.</p>
      </header>

      <section class="fit-panel" aria-labelledby="fit-panel-title">
        <aside class="figure-panel" aria-label="Garment measurement diagram">
          <svg class="measurement-figure" viewBox="0 0 260 520" role="img" aria-labelledby="figure-title">
            <title id="figure-title">Measurement points: body length, shoulder, chest, waist, hip, and sleeve</title>
            <path class="figure-head" d="M116 36c0-22 28-32 44-15 9 10 9 28 2 41l-8 13h-28l-8-15c-4-7-5-15-2-24Z"/>
            <path class="figure-body" d="M120 72h36l25 17 22 13-13 58-26-11 8 112-4 178H91l-5-178 8-112-27 11-13-58 23-13 23-17Z"/>
            <path class="figure-limb" d="m68 102-28 80 18 9 34-69m103-20 28 80-18 9-34-69M104 437l-3 49h27l4-49m25 0 3 49h27l-3-49"/>
            <path class="figure-seam" d="M138 91v329m-35-252h70m-69 55h68m-67 47h66m-64-98h62m-57-58 25 25 25-25"/>
            <g class="measure-marks"><path d="M138 97v322"/><path d="M108 103h60"/><path d="M105 158h66"/><path d="M106 205h64"/><path d="M108 252h60"/><path d="M56 165l24 8"/><path d="M180 102l25 69"/></g>
            <g class="measure-tags"><circle cx="137" cy="114" r="12"/><text x="137" y="118">B</text><circle cx="137" cy="158" r="12"/><text x="137" y="162">C</text><circle cx="137" cy="205" r="12"/><text x="137" y="209">D</text><circle cx="137" cy="252" r="12"/><text x="137" y="256">E</text><circle cx="137" cy="378" r="12"/><text x="137" y="382">A</text><circle cx="67" cy="165" r="12"/><text x="67" y="169">G</text><circle cx="194" cy="140" r="12"/><text x="194" y="144">F</text></g>
          </svg>
          <span class="figure-caption">GARMENT MEASUREMENTS · CM</span>
        </aside>

        <div class="guide-content">
          <div class="guide-title-row"><div><small>FIT &amp; SIZING</small><h2 id="fit-panel-title">Size guide</h2></div><div class="gender-switch" role="group" aria-label="Choose sizing chart"><button type="button" [class.active]="gender === 'female'" [attr.aria-pressed]="gender === 'female'" (click)="gender = 'female'">Female</button><button type="button" [class.active]="gender === 'male'" [attr.aria-pressed]="gender === 'male'" (click)="gender = 'male'">Male</button></div></div>

          <div class="recommendation-form">
            <label>Weight <span class="input-unit"><input type="number" name="weight" [(ngModel)]="weight" min="30" max="250" inputmode="decimal" aria-label="Weight in kilograms"><small>kg</small></span></label>
            <label>Height <span class="input-unit"><input type="number" name="height" [(ngModel)]="height" min="120" max="230" inputmode="numeric" aria-label="Height in centimeters"><small>cm</small></span></label>
            <div class="suggestion"><span>RECOMMENDED STARTING SIZE</span><strong>{{recommendedSize}} <small>(EU {{europeSize(recommendedSize) ?? '—'}})</small></strong></div>
          </div>

          <div class="table-wrap" role="region" aria-label="Garment size measurements" tabindex="0">
            <table>
              <thead>
                <tr><th scope="col">OUR SIZE</th><th *ngFor="let size of sizes" scope="col" [class.recommended]="size === recommendedSize">{{size}}</th></tr>
                <tr class="eu-row"><th scope="row">EUROPE SIZE</th><td *ngFor="let size of sizes" [class.recommended]="size === recommendedSize">{{europeSize(size)}}</td></tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of chart.rows"><th scope="row">{{row.label}}</th><td *ngFor="let value of row.values; let i = index" [class.recommended]="sizes[i] === recommendedSize">{{value}}</td></tr>
              </tbody>
            </table>
          </div>
          <p class="fit-note">These are approximate garment measurements. Fit can vary by style and fabric; check the individual product details when available.</p>
        </div>
      </section>
    </main>
  `,
  styles: [`
    :host{display:block;color:var(--text-strong,#211b17);font-family:Inter,Arial,sans-serif}
    .fit-page{width:min(1320px,calc(100% - 56px));min-height:65vh;margin:0 auto;padding:30px 0 64px}
    .back-link{color:var(--text-muted,#73695e);text-decoration:none;font-size:13px}
    .fit-heading{padding:23px 0 18px}.fit-heading small,.guide-title-row>div:first-child>small{color:var(--text-muted,#73695e);font-size:12px;font-weight:750;letter-spacing:.18em}
    .fit-heading h1{margin:8px 0;color:var(--text-strong,#211b17);font:600 clamp(36px,5vw,58px)/1.05 Fraunces,Georgia,serif}.fit-heading p{margin:0;color:var(--text-muted,#73695e);font-size:16px;line-height:1.6}
    .fit-panel{display:grid;grid-template-columns:minmax(240px,.38fr) minmax(0,1fr);min-height:620px;border:1px solid var(--border,#e1d6c8);background:var(--surface,#fff)}
    .figure-panel{min-width:0;padding:30px 22px 24px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:18px;background:var(--surface-2,#f7f3ed);border-inline-end:1px solid var(--border,#e1d6c8)}
    .measurement-figure{width:min(100%,260px);height:470px}.figure-head{fill:#efe1d0;stroke:#897a6d;stroke-width:2}.figure-body{fill:#fff;stroke:#897a6d;stroke-width:2.2;stroke-linejoin:round}.figure-limb{fill:#fff;stroke:#897a6d;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}.figure-seam{fill:none;stroke:#c9b9a7;stroke-width:1.6;stroke-linecap:round}.measure-marks path{stroke:#796b60;stroke-width:2}.measure-tags circle{fill:#796b60;stroke:#fff;stroke-width:1}.measure-tags text{fill:#fff;font-size:10px;font-weight:700;text-anchor:middle;font-family:Arial,sans-serif}.figure-caption{color:var(--text-muted,#73695e);font-size:10px;font-weight:700;letter-spacing:.16em}
    .guide-content{min-width:0;padding:28px clamp(20px,3.2vw,48px) 24px}.guide-title-row{display:flex;align-items:center;justify-content:space-between;gap:18px;margin-bottom:24px}.guide-title-row h2{margin:5px 0 0;font:600 clamp(25px,3vw,36px)/1.1 Fraunces,Georgia,serif}.gender-switch{display:flex;gap:4px;padding:4px;border:1px solid var(--border,#e1d6c8);background:var(--surface-2,#f7f3ed)}.gender-switch button{min-width:88px;padding:11px 16px;border:0;background:transparent;color:var(--text-muted,#73695e);font:700 13px/1 Inter,Arial,sans-serif;cursor:pointer}.gender-switch button.active{background:var(--ink-900,#211b17);color:#fff}
    .recommendation-form{display:grid;grid-template-columns:minmax(115px,.75fr) minmax(115px,.75fr) minmax(180px,1.3fr);gap:16px;align-items:end;padding-bottom:22px;border-bottom:1px solid var(--border,#e1d6c8)}.recommendation-form>label{display:grid;gap:8px;color:var(--text-muted,#73695e);font-size:13px;font-weight:600}.input-unit{display:flex;align-items:center;gap:10px}.input-unit input{width:100%;min-width:0;height:48px;box-sizing:border-box;padding:0 13px;border:1px solid var(--border,#e1d6c8);border-radius:0;background:#fff;color:var(--text-strong,#211b17);font:500 16px/1 Inter,Arial,sans-serif}.input-unit small{color:var(--text-muted,#73695e);font-size:13px}.suggestion{min-height:48px;box-sizing:border-box;padding:8px 13px;display:grid;align-content:center;gap:4px;background:var(--surface-2,#f1e8dc)}.suggestion>span{color:var(--text-muted,#73695e);font-size:9px;font-weight:700;letter-spacing:.12em}.suggestion strong{color:var(--text-strong,#211b17);font-size:16px}.suggestion strong small{font-size:12px;font-weight:500}
    .table-wrap{overflow:auto;margin-top:18px}table{width:100%;min-width:630px;border-collapse:collapse;text-align:center;white-space:nowrap}th,td{height:43px;box-sizing:border-box;padding:9px 10px;border-bottom:1px solid var(--border,#e1d6c8);color:var(--text,#312921);font-size:13px;font-variant-numeric:tabular-nums}thead th{height:42px;color:var(--text-strong,#211b17);font-size:12px}th:first-child{width:200px;text-align:start}tbody th{color:var(--text-muted,#73695e);font-size:12px;font-weight:600;text-transform:uppercase}.eu-row th,.eu-row td{border-bottom:1px solid var(--border-strong,#cdbba6);font-weight:650}.recommended{background:#eee9e2;color:var(--text-strong,#211b17)!important;font-weight:750}.fit-note{margin:17px 0 0;color:var(--text-muted,#73695e);font-size:12px;line-height:1.6}
    @media(max-width:900px){.fit-panel{grid-template-columns:minmax(190px,.32fr) minmax(0,1fr)}.figure-panel{padding:20px 12px}.measurement-figure{height:390px}.recommendation-form{grid-template-columns:repeat(2,minmax(0,1fr))}.suggestion{grid-column:1/-1}}
    @media(max-width:650px){.fit-page{width:calc(100% - 28px);padding-top:22px}.fit-heading{padding:20px 0 16px}.fit-heading p{font-size:14px}.fit-panel{grid-template-columns:1fr;min-height:0}.figure-panel{min-height:250px;padding:17px 14px;flex-direction:row;justify-content:center;border-inline-end:0;border-bottom:1px solid var(--border,#e1d6c8)}.measurement-figure{width:135px;height:245px}.figure-caption{max-width:100px;line-height:1.5}.guide-content{padding:20px 14px}.guide-title-row{align-items:flex-start;flex-direction:column;gap:12px;margin-bottom:17px}.gender-switch{width:100%;box-sizing:border-box}.gender-switch button{flex:1}.recommendation-form{gap:10px}.input-unit input{height:44px}.suggestion{min-height:46px}table{min-width:570px}th,td{height:40px;padding:8px}th:first-child{width:175px}}
  `]
})
export class SizeGuideComponent {
  readonly sizes: SizeKey[] = ['XS', 'S', 'M', 'L', 'XL', '2XL', '3XL'];
  gender: FitGender = 'female';
  weight = 55;
  height = 165;

  private readonly charts: Record<FitGender, FitChart> = {
    female: {
      eu: [32, 34, 36, 38, 40, 42, 44],
      rows: [
        { label: 'A. Body length', values: [102, 104, 106, 107, 108, 109, 110] },
        { label: 'B. Shoulder width', values: [37, 39, 41, 42, 43, 44.5, 46] },
        { label: 'C. Chest width', values: [45, 48, 51, 53, 55, 58, 61] },
        { label: 'D. Waist width', values: [43, 46, 49, 51, 53, 56, 59] },
        { label: 'E. Hip width', values: [48, 51, 54, 56, 58, 61, 64] },
        { label: 'F. Sleeve length', values: [57, 58, 59, 60, 61, 62, 63] },
        { label: 'G. Sleeve width', values: [15, 16, 17, 18, 19, 20, 21] }
      ]
    },
    male: {
      eu: [44, 46, 48, 50, 52, 54, 56],
      rows: [
        { label: 'A. Body length', values: [66, 68, 70, 72, 74, 76, 78] },
        { label: 'B. Shoulder width', values: [42, 44, 46, 48, 50, 52, 54] },
        { label: 'C. Chest width', values: [48, 51, 54, 57, 60, 63, 66] },
        { label: 'D. Waist width', values: [46, 49, 52, 55, 58, 61, 64] },
        { label: 'E. Hip width', values: [49, 52, 55, 58, 61, 64, 67] },
        { label: 'F. Sleeve length', values: [60, 61, 62, 63, 64, 65, 66] },
        { label: 'G. Sleeve width', values: [17, 18, 19, 20, 21, 22, 23] }
      ]
    }
  };

  get chart(): FitChart { return this.charts[this.gender]; }
  get recommendedSize(): SizeKey {
    const safeHeight = Math.max(120, Math.min(230, Number(this.height) || 165)) / 100;
    const safeWeight = Math.max(30, Math.min(250, Number(this.weight) || 55));
    const bmi = safeWeight / (safeHeight * safeHeight);
    const cutoffs = this.gender === 'female' ? [17.5, 19, 21, 23.5, 27, 31] : [18, 20, 22, 25, 28, 32];
    const index = cutoffs.findIndex(cutoff => bmi < cutoff);
    return this.sizes[index < 0 ? this.sizes.length - 1 : index];
  }
  europeSize(size: SizeKey): number | null {
    const index = this.sizes.indexOf(size);
    return index < 0 ? null : this.chart.eu[index];
  }
}
