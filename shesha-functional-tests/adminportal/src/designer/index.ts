import { IToolboxComponentGroup } from '@shesha-io/reactjs';
import MedFollowUpQuestions from './medFollowUpQuestions';

export const medStreamDesignerComponents: IToolboxComponentGroup[] = [
    {
        name: 'MedStream',
        components: [MedFollowUpQuestions],
        visible: true,
    },
];
