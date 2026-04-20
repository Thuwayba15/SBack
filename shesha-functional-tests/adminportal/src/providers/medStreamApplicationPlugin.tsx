import React, { FC, PropsWithChildren, useEffect } from 'react';
import { useSheshaApplication } from '@shesha-io/reactjs';
import { medStreamDesignerComponents } from '@/designer';

export const MEDSTREAM_PLUGIN_NAME = 'MedStream';

export const MedStreamApplicationPlugin: FC<PropsWithChildren> = ({ children }) => {
    const { registerFormDesignerComponents } = useSheshaApplication();

    useEffect(() => {
        registerFormDesignerComponents(MEDSTREAM_PLUGIN_NAME, medStreamDesignerComponents);
    }, [registerFormDesignerComponents]);

    return <>{children}</>;
};
